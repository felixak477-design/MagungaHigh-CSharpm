using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace MagungaHigh;

public class CommunityPostService
{
    private static readonly HttpClient http = new()
    {
        Timeout = TimeSpan.FromSeconds(30)
    };

    private static readonly SemaphoreSlim cacheLock = new(1, 1);

    private static List<CommunityPostItem> cachedPosts = new();
    private static string cachedUserId = "";
    private static DateTime cacheTime = DateTime.MinValue;

    private static readonly TimeSpan CacheDuration =
        TimeSpan.FromSeconds(20);

    private readonly FirebaseSessionService session = new();

    private static string DocumentsUrl =>
        $"https://firestore.googleapis.com/v1/projects/{FirebaseConfig.ProjectId}/databases/(default)/documents";

    // SESSION

    private async Task<(string Token, string UserId)> GetSessionAsync()
    {
        string? token = await session.GetValidIdTokenAsync();
        string? userId = await session.GetUserIdAsync();

        if (string.IsNullOrWhiteSpace(token) ||
            string.IsNullOrWhiteSpace(userId))
        {
            throw new Exception(
                "Your login session has expired. Please log in again.");
        }

        return (token, userId);
    }

    private static HttpRequestMessage CreateRequest(
        HttpMethod method,
        string url,
        string token)
    {
        var request = new HttpRequestMessage(method, url);

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return request;
    }

    private static StringContent JsonContent(JsonObject document)
    {
        return new StringContent(
            document.ToJsonString(),
            Encoding.UTF8,
            "application/json");
    }

    private static string PostPath(string postId) =>
        $"{DocumentsUrl}/communityPosts/{Uri.EscapeDataString(postId)}";

    // PUBLISH A POST

    public async Task<string> PublishPostAsync(
        string message,
        string link,
        List<string> attachmentUrls,
        List<string> attachmentNames)
    {
        var (idToken, userId) = await GetSessionAsync();

        if (attachmentUrls == null ||
            attachmentNames == null ||
            attachmentUrls.Count != attachmentNames.Count ||
            attachmentUrls.Count > 10)
        {
            throw new Exception("Invalid attachment information.");
        }

        JsonObject profile =
            await GetPublicProfileAsync(userId, idToken);

        string nickname = GetStringField(profile, "nickname");
        string institutionName =
            GetStringField(profile, "institutionName");
        string institutionType =
            GetStringField(profile, "institutionType");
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
            ["createdAt"] = TimestampField(DateTime.UtcNow),
            ["likesCount"] = IntegerField(0),
            ["commentsCount"] = IntegerField(0)
        };

        if (!string.IsNullOrWhiteSpace(photoUrl))
            fields["authorPhotoURL"] = StringField(photoUrl);

        JsonObject document = new()
        {
            ["fields"] = fields
        };

        using var request = CreateRequest(
            HttpMethod.Post,
            $"{DocumentsUrl}/communityPosts",
            idToken);

        request.Content = JsonContent(document);

        using var response = await http.SendAsync(request);
        string responseText =
            await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new Exception(GetFirebaseError(responseText));

        using var result = JsonDocument.Parse(responseText);

        if (!result.RootElement.TryGetProperty("name", out var name))
            throw new Exception("The post was saved, but its ID was not returned.");

        await InvalidateCacheAsync(userId);

        return name.GetString()?.Split('/').Last() ?? "";
    }

    // GET LATEST POSTS

    public async Task<List<CommunityPostItem>> GetLatestPostsAsync(
        bool forceRefresh = false)
    {
        var (idToken, userId) = await GetSessionAsync();

        await cacheLock.WaitAsync();

        try
        {
            if (!forceRefresh &&
                cachedUserId == userId &&
                DateTime.UtcNow - cacheTime < CacheDuration)
            {
                return cachedPosts.ToList();
            }

            string url =
                $"{DocumentsUrl}/communityPosts?pageSize=30&orderBy=createdAt%20desc";

            using var request =
                CreateRequest(HttpMethod.Get, url, idToken);

            using var response = await http.SendAsync(request);
            string responseText =
                await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new Exception(GetFirebaseError(responseText));

            using var result = JsonDocument.Parse(responseText);

            List<CommunityPostItem> posts = new();

            if (result.RootElement.TryGetProperty(
                "documents", out var documents) &&
                documents.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement document in documents.EnumerateArray())
                {
                    if (!document.TryGetProperty("fields", out var fields))
                        continue;

                    string documentName =
                        document.TryGetProperty("name", out var name)
                            ? name.GetString() ?? ""
                            : "";

                    string timestamp =
                        GetTimestampField(fields, "createdAt");

                    DateTimeOffset createdAt =
                        DateTimeOffset.TryParse(timestamp, out var parsed)
                            ? parsed
                            : DateTimeOffset.MinValue;

                    posts.Add(new CommunityPostItem
                    {
                        PostId = documentName.Split('/').Last(),
                        AuthorId = GetStringField(fields, "authorId"),
                        Nickname = GetStringField(fields, "nickname"),
                        InstitutionName =
                            GetStringField(fields, "institutionName"),
                        InstitutionType =
                            GetStringField(fields, "institutionType"),
                        AuthorPhotoURL =
                            GetStringField(fields, "authorPhotoURL"),
                        Text = GetStringField(fields, "text"),
                        Link = GetStringField(fields, "link"),
                        AttachmentUrls =
                            GetStringArrayField(fields, "attachmentUrls"),
                        AttachmentNames =
                            GetStringArrayField(fields, "attachmentNames"),
                        CreatedAt = createdAt,
                        LikesCount = 0,
                        CommentsCount = 0
                    });
                }
            }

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

    // LIKE OR UNLIKE A POST
    // Returns true when liked, false when unliked.

    public async Task<bool> ToggleLikeAsync(string postId)
    {
        if (string.IsNullOrWhiteSpace(postId))
            throw new Exception("Invalid post ID.");

        var (token, userId) = await GetSessionAsync();

        string likeUrl =
            $"{PostPath(postId)}/likes/{Uri.EscapeDataString(userId)}";

        using var checkRequest =
            CreateRequest(HttpMethod.Get, likeUrl, token);

        using var checkResponse =
            await http.SendAsync(checkRequest);

        if (checkResponse.IsSuccessStatusCode)
        {
            using var deleteRequest =
                CreateRequest(HttpMethod.Delete, likeUrl, token);

            using var deleteResponse =
                await http.SendAsync(deleteRequest);

            string deleteText =
                await deleteResponse.Content.ReadAsStringAsync();

            if (!deleteResponse.IsSuccessStatusCode)
                throw new Exception(GetFirebaseError(deleteText));

            return false;
        }

        if ((int)checkResponse.StatusCode != 404)
        {
            string error =
                await checkResponse.Content.ReadAsStringAsync();

            throw new Exception(GetFirebaseError(error));
        }

        JsonObject likeDocument = new()
        {
            ["fields"] = new JsonObject
            {
                ["userId"] = StringField(userId),
                ["createdAt"] = TimestampField(DateTime.UtcNow)
            }
        };

        using var createRequest = CreateRequest(
            HttpMethod.Post,
            $"{PostPath(postId)}/likes?documentId={Uri.EscapeDataString(userId)}",
            token);

        createRequest.Content = JsonContent(likeDocument);

        using var createResponse =
            await http.SendAsync(createRequest);

        string createText =
            await createResponse.Content.ReadAsStringAsync();

        if (!createResponse.IsSuccessStatusCode)
            throw new Exception(GetFirebaseError(createText));

        return true;
    }

    // CHECK WHETHER CURRENT USER LIKED A POST

    public async Task<bool> HasUserLikedAsync(string postId)
    {
        var (token, userId) = await GetSessionAsync();

        string url =
            $"{PostPath(postId)}/likes/{Uri.EscapeDataString(userId)}";

        using var request =
            CreateRequest(HttpMethod.Get, url, token);

        using var response = await http.SendAsync(request);

        if (response.IsSuccessStatusCode)
            return true;

        if ((int)response.StatusCode == 404)
            return false;

        string error = await response.Content.ReadAsStringAsync();
        throw new Exception(GetFirebaseError(error));
    }

    // GET POST LIKE AND COMMENT COUNTS

    public async Task<(int Likes, int Comments, bool IsLiked)>
        GetPostActivityAsync(string postId)
    {
        var likeTask = GetLikeCountAsync(postId);
        var commentTask = GetCommentCountAsync(postId);
        var likedTask = HasUserLikedAsync(postId);

        await Task.WhenAll(likeTask, commentTask, likedTask);

        return (
            await likeTask,
            await commentTask,
            await likedTask
        );
    }

    public async Task<int> GetLikeCountAsync(string postId)
    {
        var documents = await GetSubcollectionAsync(postId, "likes");
        return documents.Count;
    }

    public async Task<int> GetCommentCountAsync(string postId)
    {
        var documents = await GetSubcollectionAsync(postId, "comments");
        return documents.Count;
    }

    // ADD A COMMENT

    public async Task<string> AddCommentAsync(
        string postId,
        string text,
        List<string> attachmentUrls,
        List<string> attachmentNames,
        List<string> attachmentTypes)
    {
        if (string.IsNullOrWhiteSpace(postId))
            throw new Exception("Invalid post ID.");

        text = text?.Trim() ?? "";

        attachmentUrls ??= new List<string>();
        attachmentNames ??= new List<string>();
        attachmentTypes ??= new List<string>();

        if (string.IsNullOrWhiteSpace(text) &&
            attachmentUrls.Count == 0)
        {
            throw new Exception(
                "Write a comment or attach a file first.");
        }

        if (text.Length > 5000)
            throw new Exception("Your comment is too long.");

        if (attachmentUrls.Count > 5 ||
            attachmentUrls.Count != attachmentNames.Count ||
            attachmentUrls.Count != attachmentTypes.Count)
        {
            throw new Exception(
                "A comment can contain up to 5 valid attachments.");
        }

        var (token, userId) = await GetSessionAsync();

        JsonObject profile =
            await GetPublicProfileAsync(userId, token);

        string nickname = GetStringField(profile, "nickname");
        string photoUrl = GetStringField(profile, "photoURL");

        if (string.IsNullOrWhiteSpace(nickname))
            throw new Exception("Your profile nickname is missing.");

        JsonObject fields = new()
        {
            ["authorId"] = StringField(userId),
            ["nickname"] = StringField(nickname),
            ["text"] = StringField(text),
            ["attachmentUrls"] = StringArrayField(attachmentUrls),
            ["attachmentNames"] = StringArrayField(attachmentNames),
            ["attachmentTypes"] = StringArrayField(attachmentTypes),
            ["createdAt"] = TimestampField(DateTime.UtcNow)
        };

        if (!string.IsNullOrWhiteSpace(photoUrl))
            fields["authorPhotoURL"] = StringField(photoUrl);

        JsonObject document = new()
        {
            ["fields"] = fields
        };

        using var request = CreateRequest(
            HttpMethod.Post,
            $"{PostPath(postId)}/comments",
            token);

        request.Content = JsonContent(document);

        using var response = await http.SendAsync(request);
        string responseText =
            await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new Exception(GetFirebaseError(responseText));

        using var result = JsonDocument.Parse(responseText);

        if (!result.RootElement.TryGetProperty("name", out var name))
            throw new Exception("The comment was saved, but its ID was not returned.");

        return name.GetString()?.Split('/').Last() ?? "";
    }

    // GET COMMENTS FOR A POST

    public async Task<List<CommunityCommentItem>> GetCommentsAsync(
        string postId)
    {
        var documents =
            await GetSubcollectionAsync(postId, "comments");

        List<CommunityCommentItem> comments = new();

        foreach (JsonElement document in documents)
        {
            if (!document.TryGetProperty("fields", out var fields))
                continue;

            string documentName =
                document.TryGetProperty("name", out var name)
                    ? name.GetString() ?? ""
                    : "";

            string timestamp =
                GetTimestampField(fields, "createdAt");

            DateTimeOffset createdAt =
                DateTimeOffset.TryParse(timestamp, out var parsed)
                    ? parsed
                    : DateTimeOffset.MinValue;

            comments.Add(new CommunityCommentItem
            {
                CommentId = documentName.Split('/').Last(),
                AuthorId = GetStringField(fields, "authorId"),
                Nickname = GetStringField(fields, "nickname"),
                AuthorPhotoURL =
                    GetStringField(fields, "authorPhotoURL"),
                Text = GetStringField(fields, "text"),
                AttachmentUrls =
                    GetStringArrayField(fields, "attachmentUrls"),
                AttachmentNames =
                    GetStringArrayField(fields, "attachmentNames"),
                AttachmentTypes =
                    GetStringArrayField(fields, "attachmentTypes"),
                CreatedAt = createdAt
            });
        }

        return comments
            .OrderBy(c => c.CreatedAt)
            .ToList();
    }

    // DELETE A COMMENT

    public async Task DeleteCommentAsync(
        string postId,
        string commentId)
    {
        var (token, _) = await GetSessionAsync();

        string url =
            $"{PostPath(postId)}/comments/{Uri.EscapeDataString(commentId)}";

        using var request =
            CreateRequest(HttpMethod.Delete, url, token);

        using var response = await http.SendAsync(request);
        string responseText =
            await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new Exception(GetFirebaseError(responseText));
    }

    // LIST A SUBCOLLECTION, INCLUDING NEXT PAGES

    private async Task<List<JsonElement>> GetSubcollectionAsync(
        string postId,
        string collection)
    {
        var (token, _) = await GetSessionAsync();

        List<JsonElement> documents = new();
        string? pageToken = null;

        do
        {
            string url =
                $"{PostPath(postId)}/{collection}?pageSize=1000";

            if (!string.IsNullOrWhiteSpace(pageToken))
                url += "&pageToken=" + Uri.EscapeDataString(pageToken);

            using var request =
                CreateRequest(HttpMethod.Get, url, token);

            using var response = await http.SendAsync(request);
            string responseText =
                await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new Exception(GetFirebaseError(responseText));

            using var result = JsonDocument.Parse(responseText);

            if (result.RootElement.TryGetProperty(
                "documents", out var items) &&
                items.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in items.EnumerateArray())
                    documents.Add(item.Clone());
            }

            pageToken =
                result.RootElement.TryGetProperty(
                    "nextPageToken", out var next)
                    ? next.GetString()
                    : null;

        } while (!string.IsNullOrWhiteSpace(pageToken));

        return documents;
    }

    // CLEAR CACHE

    public static async Task InvalidateCacheAsync(string userId = "")
    {
        await cacheLock.WaitAsync();
        try
        {
            if (string.IsNullOrWhiteSpace(userId) ||
                cachedUserId == userId)
            {
                cachedPosts.Clear();
                cachedUserId = "";
                cacheTime = DateTime.MinValue;
            }
        }
        finally
        {
            cacheLock.Release();
        }
    }

    public static void InvalidateCache(string userId = "")
    {
        _ = InvalidateCacheAsync(userId);
    }

    // READ PUBLIC PROFILE

    private async Task<JsonObject> GetPublicProfileAsync(
        string userId,
        string idToken)
    {
        string url =
            $"{DocumentsUrl}/publicProfiles/{Uri.EscapeDataString(userId)}";

        using var request =
            CreateRequest(HttpMethod.Get, url, idToken);

        using var response = await http.SendAsync(request);
        string responseText =
            await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new Exception(GetFirebaseError(responseText));

        JsonObject? root =
            JsonNode.Parse(responseText) as JsonObject;

        JsonObject? fields =
            root?["fields"] as JsonObject;

        if (fields == null)
            throw new Exception("Your public profile document was not found.");

        return fields;
    }

    // FIRESTORE FIELD HELPERS

    private static JsonObject StringField(string value) =>
        new()
        {
            ["stringValue"] = value ?? ""
        };

    private static JsonObject StringArrayField(List<string> values)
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

    private static JsonObject TimestampField(DateTime date) =>
        new()
        {
            ["timestampValue"] = date.ToUniversalTime().ToString("O")
        };

    private static JsonObject IntegerField(int value) =>
        new()
        {
            ["integerValue"] = value.ToString()
        };

    private static string GetStringField(
        JsonObject fields,
        string fieldName)
    {
        if (fields[fieldName] is JsonObject fieldObj &&
            fieldObj["stringValue"] is JsonValue val &&
            val.TryGetValue<string>(out string? str))
        {
            return str ?? "";
        }

        return "";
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
            if (item.TryGetProperty("stringValue", out var value))
                values.Add(value.GetString() ?? "");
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

    private static string GetFirebaseError(string responseText)
    {
        try
        {
            using var document = JsonDocument.Parse(responseText);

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

// COMMENT MODEL

public class CommunityCommentItem
{
    public string CommentId { get; set; } = "";
    public string AuthorId { get; set; } = "";
    public string Nickname { get; set; } = "";
    public string AuthorPhotoURL { get; set; } = "";
    public string Text { get; set; } = "";

    public List<string> AttachmentUrls { get; set; } = new();
    public List<string> AttachmentNames { get; set; } = new();
    public List<string> AttachmentTypes { get; set; } = new();

    public DateTimeOffset CreatedAt { get; set; }
}
