
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Linq;

namespace MagungaHigh;

public class CommunityPostService
{
    private static readonly HttpClient http = new();

    private static readonly SemaphoreSlim cacheLock = new(1, 1);

    private static List<CommunityPostItem> cachedPosts = new();

    private static string cachedUserId = "";

    private static DateTime cacheTime = DateTime.MinValue;

    private static readonly TimeSpan CacheDuration =
        TimeSpan.FromSeconds(20);

    private readonly FirebaseSessionService session = new();

    private static string DocumentsUrl =>
        $"https://firestore.googleapis.com/v1/projects/{FirebaseConfig.ProjectId}/databases/(default)/documents";

    // PUBLISH A POST

    public async Task<string> PublishPostAsync(
        string message,
        string link,
        List<string> attachmentUrls,
        List<string> attachmentNames)
    {
        string? idToken = await session.GetValidIdTokenAsync();
        string? userId = await session.GetUserIdAsync();

        if (string.IsNullOrWhiteSpace(idToken) ||
            string.IsNullOrWhiteSpace(userId))
        {
            throw new Exception(
                "Your login session has expired. Please log in again.");
        }

        if (attachmentUrls == null ||
            attachmentNames == null ||
            attachmentUrls.Count != attachmentNames.Count ||
            attachmentUrls.Count > 10)
        {
            throw new Exception("Invalid attachment information.");
        }

        JsonObject profile = await GetPublicProfileAsync(
            userId, idToken);

        string nickname = GetStringField(profile, "nickname");

        string institutionName = GetStringField(
            profile, "institutionName");

        string institutionType = GetStringField(
            profile, "institutionType");

        string photoUrl = GetStringField(profile, "photoURL");

        if (string.IsNullOrWhiteSpace(nickname) ||
            string.IsNullOrWhiteSpace(institutionName) ||
            string.IsNullOrWhiteSpace(institutionType))
        {
            throw new Exception(
                "Your public profile is incomplete. Please update it first.");
        }

        JsonObject fields = new()
        {
            ["authorId"] = StringField(userId),
            ["nickname"] = StringField(nickname),
            ["institutionName"] = StringField(institutionName),
            ["institutionType"] = StringField(institutionType),
            ["text"] = StringField(message),
            ["link"] = StringField(link),
            ["attachmentUrls"] = StringArrayField(attachmentUrls),
            ["attachmentNames"] = StringArrayField(attachmentNames),

            ["createdAt"] = new JsonObject
            {
                ["timestampValue"] = DateTime.UtcNow.ToString("O")
            },

            ["likesCount"] = new JsonObject
            {
                ["integerValue"] = "0"
            },

            ["commentsCount"] = new JsonObject
            {
                ["integerValue"] = "0"
            }
        };

        if (!string.IsNullOrWhiteSpace(photoUrl))
        {
            fields["authorPhotoURL"] = StringField(photoUrl);
        }

        JsonObject document = new()
        {
            ["fields"] = fields
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"{DocumentsUrl}/communityPosts");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", idToken);

        request.Content = new StringContent(
            document.ToJsonString(),
            Encoding.UTF8,
            "application/json");

        using var response = await http.SendAsync(request);

        string responseText =
            await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception(GetFirebaseError(responseText));
        }

        using var result = JsonDocument.Parse(responseText);

        if (!result.RootElement.TryGetProperty(
            "name", out var nameElement))
        {
            throw new Exception(
                "The post was saved, but its ID was not returned.");
        }

        string? fullName = nameElement.GetString();

        // Invalidate old feed after successful publishing.

        InvalidateCache(userId);

        return fullName?.Split('/').Last() ?? "";
    }

    // GET LATEST POSTS
    // Uses Firestore sorting and a short-lived cache.

    public async Task<List<CommunityPostItem>> GetLatestPostsAsync(
        bool forceRefresh = false)
    {
        string? idToken = await session.GetValidIdTokenAsync();
        string? userId = await session.GetUserIdAsync();

        if (string.IsNullOrWhiteSpace(idToken) ||
            string.IsNullOrWhiteSpace(userId))
        {
            throw new Exception(
                "Your login session has expired. Please log in again.");
        }

        // Return cached posts when available.

        if (!forceRefresh &&
            cachedUserId == userId &&
            DateTime.UtcNow - cacheTime < CacheDuration)
        {
            return cachedPosts.ToList();
        }

        await cacheLock.WaitAsync();

        try
        {
            // Check cache again after acquiring the lock.

            if (!forceRefresh &&
                cachedUserId == userId &&
                DateTime.UtcNow - cacheTime < CacheDuration)
            {
                return cachedPosts.ToList();
            }

            // Ask Firestore to return newest posts first.

            string url =
                $"{DocumentsUrl}/communityPosts?pageSize=30&orderBy=createdAt%20desc";

            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                url);

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", idToken);

            using var response = await http.SendAsync(request);

            string responseText =
                await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception(GetFirebaseError(responseText));
            }

            using var result = JsonDocument.Parse(responseText);

            List<CommunityPostItem> posts = new();

            if (result.RootElement.TryGetProperty(
                "documents", out var documents) &&
                documents.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement document in
                    documents.EnumerateArray())
                {
                    if (!document.TryGetProperty(
                        "fields", out var fields))
                    {
                        continue;
                    }

                    string documentName = "";

                    if (document.TryGetProperty(
                        "name", out var name))
                    {
                        documentName = name.GetString() ?? "";
                    }

                    string postId =
                        documentName.Split('/').Last();

                    string timestamp = GetTimestampField(
                        fields, "createdAt");

                    DateTimeOffset createdAt =
                        DateTimeOffset.TryParse(
                            timestamp, out var parsedDate)
                            ? parsedDate
                            : DateTimeOffset.MinValue;

                    posts.Add(new CommunityPostItem
                    {
                        PostId = postId,

                        AuthorId = GetStringField(
                            fields, "authorId"),

                        Nickname = GetStringField(
                            fields, "nickname"),

                        InstitutionName = GetStringField(
                            fields, "institutionName"),

                        InstitutionType = GetStringField(
                            fields, "institutionType"),

                        AuthorPhotoURL = GetStringField(
                            fields, "authorPhotoURL"),

                        Text = GetStringField(
                            fields, "text"),

                        Link = GetStringField(
                            fields, "link"),

                        AttachmentUrls = GetStringArrayField(
                            fields, "attachmentUrls"),

                        AttachmentNames = GetStringArrayField(
                            fields, "attachmentNames"),

                        CreatedAt = createdAt,

                        LikesCount = GetIntegerField(
                            fields, "likesCount"),

                        CommentsCount = GetIntegerField(
                            fields, "commentsCount")
                    });
                }
            }

            // Store results in memory.

            cachedPosts = posts
                .OrderByDescending(p => p.CreatedAt)
                .ToList();

            cachedUserId = userId;

            cacheTime = DateTime.UtcNow;

            return cachedPosts.ToList();
        }
        finally
        {
            cacheLock.Release();
        }
    }

    // CLEAR CACHE

    public static void InvalidateCache(string userId = "")
    {
        if (string.IsNullOrWhiteSpace(userId) ||
            cachedUserId == userId)
        {
            cachedPosts.Clear();
            cachedUserId = "";
            cacheTime = DateTime.MinValue;
        }
    }

    // READ PUBLIC PROFILE

    private async Task<JsonObject> GetPublicProfileAsync(
        string userId,
        string idToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"{DocumentsUrl}/publicProfiles/{Uri.EscapeDataString(userId)}");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", idToken);

        using var response = await http.SendAsync(request);

        string responseText =
            await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception(GetFirebaseError(responseText));
        }

        JsonObject? root =
            JsonNode.Parse(responseText)?.AsObject();

        JsonObject? fields =
            root?["fields"]?.AsObject();

        if (fields == null)
        {
            throw new Exception(
                "Your public profile document was not found.");
        }

        return fields;
    }

    // FIRESTORE FIELD HELPERS

    private static JsonObject StringField(string value)
    {
        return new JsonObject
        {
            ["stringValue"] = value
        };
    }

    private static JsonObject StringArrayField(
        List<string> values)
    {
        JsonArray array = new();

        foreach (string value in values)
        {
            array.Add(new JsonObject
            {
                ["stringValue"] = value
            });
        }

        return new JsonObject
        {
            ["arrayValue"] = new JsonObject
            {
                ["values"] = array
            }
        };
    }

    private static string GetStringField(
        JsonObject fields,
        string fieldName)
    {
        return fields[fieldName]?["stringValue"]?.GetValue<string>()
            ?? "";
    }

    private static string GetStringField(
        JsonElement fields,
        string fieldName)
    {
        if (fields.TryGetProperty(fieldName, out var field) &&
            field.TryGetProperty("stringValue", out var value))
        {
            return value.GetString() ?? "";
        }

        return "";
    }

    private static List<string> GetStringArrayField(
        JsonElement fields,
        string fieldName)
    {
        List<string> values = new();

        if (!fields.TryGetProperty(fieldName, out var field) ||
            !field.TryGetProperty("arrayValue", out var array) ||
            !array.TryGetProperty("values", out var items) ||
            items.ValueKind != JsonValueKind.Array)
        {
            return values;
        }

        foreach (var item in items.EnumerateArray())
        {
            if (item.TryGetProperty(
                "stringValue", out var value))
            {
                values.Add(value.GetString() ?? "");
            }
        }

        return values;
    }

    private static string GetTimestampField(
        JsonElement fields,
        string fieldName)
    {
        if (fields.TryGetProperty(fieldName, out var field) &&
            field.TryGetProperty("timestampValue", out var value))
        {
            return value.GetString() ?? "";
        }

        return "";
    }

    private static int GetIntegerField(
        JsonElement fields,
        string fieldName)
    {
        if (fields.TryGetProperty(fieldName, out var field) &&
            field.TryGetProperty("integerValue", out var value) &&
            int.TryParse(value.GetString(), out int number))
        {
            return number;
        }

        return 0;
    }

    private static string GetFirebaseError(string responseText)
    {
        try
        {
            using var document =
                JsonDocument.Parse(responseText);

            if (document.RootElement.TryGetProperty(
                "error", out var error) &&
                error.TryGetProperty(
                "message", out var message))
            {
                return message.GetString()
                    ?? "An unknown Firebase error occurred.";
            }
        }
        catch
        {
            // Use general error below.
        }

        return "An unexpected database error occurred.";
    }
}

// POST MODEL

public class CommunityPostItem
{
    public string PostId { get; set; } = "";
    public string AuthorId { get; set; } = "";
    public string Nickname { get; set; } = "";
    public string InstitutionName { get; set; } = "";
    public string InstitutionType { get; set; } = "";
    public string AuthorPhotoURL { get; set; } = "";
    public string Text { get; set; } = "";
    public string Link { get; set; } = "";

    public List<string> AttachmentUrls { get; set; } = new();
    public List<string> AttachmentNames { get; set; } = new();

    public DateTimeOffset CreatedAt { get; set; }

    public int LikesCount { get; set; }
    public int CommentsCount { get; set; }
}
