using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace MagungaHigh;

public sealed class FirestoreMemberItem
{
    public string Uid { get; set; } = string.Empty;
    public string DisplayName { get; set; } = "Zenova Member";
    public string InstitutionName { get; set; } = "Zenova";
    public string PhotoUrl { get; set; } = string.Empty;
}

public sealed class FirestoreTextChatSummary
{
    public string ChatId { get; set; } = string.Empty;
    public string PeerUid { get; set; } = string.Empty;
    public string LastMessage { get; set; } = string.Empty;
    public string LastSenderId { get; set; } = string.Empty;
    public bool LastRead { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class FirestoreTextMessageItem
{
    public string TextId { get; set; } = string.Empty;
    public string SenderId { get; set; } = string.Empty;
    public string RecipientId { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsRead { get; set; }
}

public sealed class FirestoreTextService
{
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(15)
    };

    private readonly string projectId;
    private readonly string databaseId;

    public FirestoreTextService(string projectId, string databaseId = "(default)")
    {
        this.projectId = projectId.Trim();
        this.databaseId = databaseId.Trim();
    }

    private string BaseDocumentsUrl =>
        $"https://firestore.googleapis.com/v1/projects/{projectId}/databases/{databaseId}/documents";

    public static string BuildDirectChatId(string uidA, string uidB)
    {
        string[] ordered = new[] { uidA, uidB }
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToArray();
        return $"{ordered[0]}_{ordered[1]}";
    }

    public async Task<List<FirestoreMemberItem>> GetMembersAsync(
        string currentUid,
        string? idToken = null)
    {
        string url = $"{BaseDocumentsUrl}/publicProfiles?pageSize=100";
        using HttpRequestMessage request = CreateAuthorizedRequest(HttpMethod.Get, url, idToken);
        using HttpResponseMessage response = await Http.SendAsync(request);
        response.EnsureSuccessStatusCode();

        string json = await response.Content.ReadAsStringAsync();
        using JsonDocument doc = JsonDocument.Parse(json);

        var results = new List<FirestoreMemberItem>();
        if (!doc.RootElement.TryGetProperty("documents", out JsonElement docsElem) ||
            docsElem.ValueKind != JsonValueKind.Array)
        {
            return results;
        }

        foreach (JsonElement docElem in docsElem.EnumerateArray())
        {
            string uid = ExtractDocumentId(docElem);
            if (string.IsNullOrWhiteSpace(uid) || uid == currentUid)
                continue;

            JsonElement fields = docElem.GetProperty("fields");
            string nickname = GetStringField(fields, "nickname");
            string legacyName = GetStringField(fields, "name");
            string displayName = !string.IsNullOrWhiteSpace(nickname)
                ? nickname
                : (!string.IsNullOrWhiteSpace(legacyName) ? legacyName : "Zenova Member");

            results.Add(new FirestoreMemberItem
            {
                Uid = uid,
                DisplayName = displayName,
                InstitutionName = GetStringField(fields, "institutionName", "Zenova"),
                PhotoUrl = GetStringField(fields, "photoURL")
            });
        }

        return results.OrderBy(m => m.DisplayName).ToList();
    }

    public async Task<List<FirestoreTextChatSummary>> GetTextChatsAsync(
        string currentUid,
        string? idToken = null)
    {
        string runQueryUrl = $"{BaseDocumentsUrl}:runQuery";
        var queryPayload = new
        {
            structuredQuery = new
            {
                from = new[] { new { collectionId = "textChats" } },
                where = new
                {
                    fieldFilter = new
                    {
                        field = new { fieldPath = "participants" },
                        op = "ARRAY_CONTAINS",
                        value = new { stringValue = currentUid }
                    }
                }
            }
        };

        using HttpRequestMessage request = CreateAuthorizedRequest(HttpMethod.Post, runQueryUrl, idToken);
        request.Content = new StringContent(JsonSerializer.Serialize(queryPayload), Encoding.UTF8, "application/json");

        using HttpResponseMessage response = await Http.SendAsync(request);
        response.EnsureSuccessStatusCode();

        string json = await response.Content.ReadAsStringAsync();
        using JsonDocument doc = JsonDocument.Parse(json);

        var chats = new List<FirestoreTextChatSummary>();
        if (doc.RootElement.ValueKind != JsonValueKind.Array)
            return chats;

        foreach (JsonElement row in doc.RootElement.EnumerateArray())
        {
            if (!row.TryGetProperty("document", out JsonElement docElem))
                continue;

            string chatId = ExtractDocumentId(docElem);
            JsonElement fields = docElem.GetProperty("fields");

            List<string> participants = GetStringArrayField(fields, "participants");
            string peerUid = participants.FirstOrDefault(p => p != currentUid) ?? string.Empty;

            chats.Add(new FirestoreTextChatSummary
            {
                ChatId = chatId,
                PeerUid = peerUid,
                LastMessage = GetStringField(fields, "lastMessage"),
                LastSenderId = GetStringField(fields, "lastSenderId"),
                LastRead = GetBoolField(fields, "lastRead"),
                UpdatedAt = GetTimestampField(fields, "updatedAt")
            });
        }

        return chats.OrderByDescending(c => c.UpdatedAt).ToList();
    }

    public async Task<List<FirestoreTextMessageItem>> GetMessagesAsync(
        string chatId,
        string? idToken = null)
    {
        string url = $"{BaseDocumentsUrl}/textChats/{Uri.EscapeDataString(chatId)}/texts?pageSize=100";
        using HttpRequestMessage request = CreateAuthorizedRequest(HttpMethod.Get, url, idToken);
        using HttpResponseMessage response = await Http.SendAsync(request);
        response.EnsureSuccessStatusCode();

        string json = await response.Content.ReadAsStringAsync();
        using JsonDocument doc = JsonDocument.Parse(json);

        var list = new List<FirestoreTextMessageItem>();
        if (!doc.RootElement.TryGetProperty("documents", out JsonElement docsElem) ||
            docsElem.ValueKind != JsonValueKind.Array)
        {
            return list;
        }

        foreach (JsonElement docElem in docsElem.EnumerateArray())
        {
            JsonElement fields = docElem.GetProperty("fields");
            list.Add(new FirestoreTextMessageItem
            {
                TextId = ExtractDocumentId(docElem),
                SenderId = GetStringField(fields, "senderId"),
                RecipientId = GetStringField(fields, "recipientId"),
                SenderName = GetStringField(fields, "senderName", "Member"),
                Text = GetStringField(fields, "text"),
                CreatedAt = GetTimestampField(fields, "createdAt"),
                IsRead = GetBoolField(fields, "isRead")
            });
        }

        return list.OrderBy(m => m.CreatedAt).ToList();
    }

    public async Task SendTextAsync(
        string currentUid,
        string senderName,
        string recipientUid,
        string text,
        string? idToken = null)
    {
        string chatId = BuildDirectChatId(currentUid, recipientUid);
        string textId = Guid.NewGuid().ToString("N");
        string nowIso = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);

        string[] orderedParticipants = new[] { currentUid, recipientUid }
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToArray();

        string chatUrl = $"{BaseDocumentsUrl}/textChats/{Uri.EscapeDataString(chatId)}";
        var chatBody = new
        {
            fields = new Dictionary<string, object>
            {
                ["participants"] = new
                {
                    arrayValue = new
                    {
                        values = orderedParticipants.Select(p => new { stringValue = p }).ToArray()
                    }
                },
                ["lastMessage"] = new { stringValue = text },
                ["lastSenderId"] = new { stringValue = currentUid },
                ["lastRead"] = new { booleanValue = false },
                ["updatedAt"] = new { timestampValue = nowIso }
            }
        };

        using HttpRequestMessage chatReq = CreateAuthorizedRequest(HttpMethod.Patch, chatUrl, idToken);
        chatReq.Content = new StringContent(JsonSerializer.Serialize(chatBody), Encoding.UTF8, "application/json");
        using HttpResponseMessage chatResp = await Http.SendAsync(chatReq);
        chatResp.EnsureSuccessStatusCode();

        string textUrl = $"{BaseDocumentsUrl}/textChats/{Uri.EscapeDataString(chatId)}/texts?documentId={Uri.EscapeDataString(textId)}";
        var textBody = new
        {
            fields = new Dictionary<string, object>
            {
                ["senderId"] = new { stringValue = currentUid },
                ["recipientId"] = new { stringValue = recipientUid },
                ["senderName"] = new { stringValue = senderName },
                ["text"] = new { stringValue = text },
                ["createdAt"] = new { timestampValue = nowIso },
                ["isRead"] = new { booleanValue = false }
            }
        };

        using HttpRequestMessage textReq = CreateAuthorizedRequest(HttpMethod.Post, textUrl, idToken);
        textReq.Content = new StringContent(JsonSerializer.Serialize(textBody), Encoding.UTF8, "application/json");
        using HttpResponseMessage textResp = await Http.SendAsync(textReq);
        textResp.EnsureSuccessStatusCode();
    }

    public async Task MarkIncomingTextsAsReadAsync(
        string chatId,
        string currentUid,
        string? idToken = null)
    {
        List<FirestoreTextMessageItem> messages = await GetMessagesAsync(chatId, idToken);
        bool anyMarked = false;

        foreach (FirestoreTextMessageItem msg in messages.Where(m => m.RecipientId == currentUid && !m.IsRead))
        {
            string msgUrl = $"{BaseDocumentsUrl}/textChats/{Uri.EscapeDataString(chatId)}/texts/{Uri.EscapeDataString(msg.TextId)}?updateMask.fieldPaths=isRead";
            var patchBody = new
            {
                fields = new Dictionary<string, object>
                {
                    ["isRead"] = new { booleanValue = true }
                }
            };

            using HttpRequestMessage req = CreateAuthorizedRequest(HttpMethod.Patch, msgUrl, idToken);
            req.Content = new StringContent(JsonSerializer.Serialize(patchBody), Encoding.UTF8, "application/json");
            using HttpResponseMessage resp = await Http.SendAsync(req);
            if (resp.IsSuccessStatusCode)
                anyMarked = true;
        }

        if (anyMarked)
        {
            string chatUrl = $"{BaseDocumentsUrl}/textChats/{Uri.EscapeDataString(chatId)}?updateMask.fieldPaths=lastRead";
            var chatPatch = new
            {
                fields = new Dictionary<string, object>
                {
                    ["lastRead"] = new { booleanValue = true }
                }
            };

            using HttpRequestMessage chatReq = CreateAuthorizedRequest(HttpMethod.Patch, chatUrl, idToken);
            chatReq.Content = new StringContent(JsonSerializer.Serialize(chatPatch), Encoding.UTF8, "application/json");
            using HttpResponseMessage chatResp = await Http.SendAsync(chatReq);
            chatResp.EnsureSuccessStatusCode();
        }
    }

    private static HttpRequestMessage CreateAuthorizedRequest(HttpMethod method, string url, string? idToken)
    {
        var req = new HttpRequestMessage(method, url);
        if (!string.IsNullOrWhiteSpace(idToken))
        {
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", idToken);
        }
        return req;
    }

    private static string ExtractDocumentId(JsonElement docElem)
    {
        if (!docElem.TryGetProperty("name", out JsonElement nameProp))
            return string.Empty;

        string fullPath = nameProp.GetString() ?? string.Empty;
        int idx = fullPath.LastIndexOf('/');
        return idx >= 0 ? fullPath[(idx + 1)..] : fullPath;
    }

    private static string GetStringField(JsonElement fields, string key, string fallback = "")
    {
        if (!fields.TryGetProperty(key, out JsonElement prop))
            return fallback;

        if (prop.TryGetProperty("stringValue", out JsonElement strVal))
            return strVal.GetString() ?? fallback;

        return fallback;
    }

    private static bool GetBoolField(JsonElement fields, string key)
    {
        if (!fields.TryGetProperty(key, out JsonElement prop))
            return false;

        if (prop.TryGetProperty("booleanValue", out JsonElement boolVal) &&
            boolVal.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            return boolVal.GetBoolean();
        }

        return false;
    }

    private static DateTimeOffset GetTimestampField(JsonElement fields, string key)
    {
        if (!fields.TryGetProperty(key, out JsonElement prop))
            return DateTimeOffset.UtcNow;

        if (prop.TryGetProperty("timestampValue", out JsonElement tsVal) &&
            DateTimeOffset.TryParse(tsVal.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset parsed))
        {
            return parsed;
        }

        return DateTimeOffset.UtcNow;
    }

    private static List<string> GetStringArrayField(JsonElement fields, string key)
    {
        var items = new List<string>();
        if (!fields.TryGetProperty(key, out JsonElement prop))
            return items;

        if (prop.TryGetProperty("arrayValue", out JsonElement arrElem) &&
            arrElem.TryGetProperty("values", out JsonElement valuesElem) &&
            valuesElem.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in valuesElem.EnumerateArray())
            {
                if (item.TryGetProperty("stringValue", out JsonElement sVal))
                {
                    string? s = sVal.GetString();
                    if (!string.IsNullOrWhiteSpace(s))
                        items.Add(s);
                }
            }
        }

        return items;
    }
}
