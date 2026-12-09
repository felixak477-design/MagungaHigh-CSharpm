
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MagungaHigh;

public class CommunityPostService
{
    private static readonly HttpClient http = new();

    private readonly FirebaseSessionService session = new();

    private static string DocumentsUrl =>
        $"https://firestore.googleapis.com/v1/projects/{FirebaseConfig.ProjectId}/databases/(default)/documents";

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

        if (attachmentUrls.Count != attachmentNames.Count)
        {
            throw new Exception(
                "The attachment information is incomplete.");
        }

        if (attachmentUrls.Count > 10)
        {
            throw new Exception(
                "You can upload a maximum of 10 attachments.");
        }

        // Read the public profile of the logged-in member.
        JsonObject profile = await GetPublicProfileAsync(
            userId,
            idToken);

        string nickname = GetStringField(profile, "nickname");
        string institutionName = GetStringField(
            profile, "institutionName");

        string institutionType = GetStringField(
            profile, "institutionType");

        string photoUrl = GetStringField(
            profile, "photoURL");

        if (string.IsNullOrWhiteSpace(nickname) ||
            string.IsNullOrWhiteSpace(institutionName) ||
            string.IsNullOrWhiteSpace(institutionType))
        {
            throw new Exception(
                "Your public profile is incomplete. Please update your profile first.");
        }

        // Prepare the Firestore document.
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
                ["timestampValue"] =
                    DateTime.UtcNow.ToString("O")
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

        string json = document.ToJsonString();

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"{DocumentsUrl}/communityPosts");

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", idToken);

        request.Content = new StringContent(
            json,
            Encoding.UTF8,
            "application/json");

        using var response = await http.SendAsync(request);

        string responseText =
            await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception(
                GetFirebaseError(responseText));
        }

        using var result = JsonDocument.Parse(responseText);

        if (!result.RootElement.TryGetProperty(
            "name", out var nameElement))
        {
            throw new Exception(
                "The post was saved, but its document ID was not returned.");
        }

        string? fullName = nameElement.GetString();

        return fullName?.Split('/').Last() ?? "";
    }

    private async Task<JsonObject> GetPublicProfileAsync(
        string userId,
        string idToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"{DocumentsUrl}/publicProfiles/{Uri.EscapeDataString(userId)}");

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", idToken);

        using var response = await http.SendAsync(request);

        string responseText =
            await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception(
                "Could not load your public profile. " +
                GetFirebaseError(responseText));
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

    private static string GetFirebaseError(string responseText)
    {
        try
        {
            using var document =
                JsonDocument.Parse(responseText);

            if (document.RootElement.TryGetProperty(
                "error", out var error))
            {
                if (error.TryGetProperty(
                    "message", out var message))
                {
                    return message.GetString()
                        ?? "An unknown Firebase error occurred.";
                }
            }
        }
        catch
        {
            // Use the general error below if the response isn't JSON.
        }

        return "An unexpected database error occurred.";
    }
}
