
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace MagungaHigh;

public class FirebaseAuthService
{
    private static readonly HttpClient http = new();

    private static string AuthUrl =>
        "https://identitytoolkit.googleapis.com/v1/accounts";

    private static string FirestoreUrl =>
        $"https://firestore.googleapis.com/v1/projects/{FirebaseConfig.ProjectId}/databases/(default)/documents";

    private static string Key => FirebaseConfig.ApiKey;

    public async Task<AuthUser> RegisterAsync(
        string email,
        string password)
    {
        var url = $"{AuthUrl}:signUp?key={Key}";

        var response = await PostAsync(url, new
        {
            email,
            password,
            returnSecureToken = true
        });

        string idToken = response.GetProperty("idToken").GetString()!;
        string refreshToken = response.GetProperty("refreshToken").GetString()!;
        string userId = response.GetProperty("localId").GetString()!;

        await SendVerificationEmailAsync(idToken);

        return new AuthUser
        {
            UserId = userId,
            Email = email,
            IdToken = idToken,
            RefreshToken = refreshToken
        };
    }

    // Creates the account and saves the member's profile.
    public async Task<AuthUser> RegisterMemberAsync(
        string realName,
        string username,
        string nickname,
        string email,
        string phone,
        string dateOfBirth,
        string institutionName,
        string institutionType,
        string password)
    {
        var user = await RegisterAsync(email, password);

        try
        {
            string timestamp = DateTime.UtcNow.ToString("O");

            // Private information.
            var privateProfile = new
            {
                fields = new
                {
                    realName = StringField(realName),
                    username = StringField(username),
                    nickname = StringField(nickname),
                    email = StringField(email),
                    phone = StringField(phone),
                    dateOfBirth = StringField(dateOfBirth),
                    institutionName = StringField(institutionName),
                    institutionType = StringField(institutionType),
                    role = StringField("member"),
                    status = StringField("approved"),
                    createdAt = TimestampField(timestamp)
                }
            };

            await SaveDocumentAsync(
                $"users/{user.UserId}",
                privateProfile,
                user.IdToken);

            // Public information only.
            var publicProfile = new
            {
                fields = new
                {
                    nickname = StringField(nickname),
                    institutionName = StringField(institutionName),
                    institutionType = StringField(institutionType),
                    createdAt = TimestampField(timestamp)
                }
            };

            await SaveDocumentAsync(
                $"publicProfiles/{user.UserId}",
                publicProfile,
                user.IdToken);

            return user;
        }
        catch
        {
            // Do not silently leave an incomplete profile.
            await DeleteUnfinishedAccountAsync(user.IdToken);
            throw;
        }
    }

    private static object StringField(string value)
    {
        return new { stringValue = value };
    }

    private static object TimestampField(string value)
    {
        return new { timestampValue = value };
    }

    private static async Task SaveDocumentAsync(
        string documentPath,
        object data,
        string idToken)
    {
        string url =
            $"{FirestoreUrl}/{documentPath}?key={Key}";

        using var request = new HttpRequestMessage(
            HttpMethod.Patch,
            url);

        request.Headers.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                idToken);

        request.Content = new StringContent(
            JsonSerializer.Serialize(data),
            Encoding.UTF8,
            "application/json");

        using var response = await http.SendAsync(request);

        string responseText =
            await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception(
                GetErrorMessage(responseText));
        }
    }

    private static async Task DeleteUnfinishedAccountAsync(
        string idToken)
    {
        try
        {
            await PostAsync(
                $"{AuthUrl}:delete?key={Key}",
                new { idToken });
        }
        catch
        {
            // Preserve the original registration error.
        }
    }

    public async Task SendVerificationEmailAsync(
        string idToken)
    {
        await PostAsync(
            $"{AuthUrl}:sendOobCode?key={Key}",
            new
            {
                requestType = "VERIFY_EMAIL",
                idToken
            });
    }

    public async Task<AuthUser> LoginAsync(
        string email,
        string password)
    {
        var loginResponse = await PostAsync(
            $"{AuthUrl}:signInWithPassword?key={Key}",
            new
            {
                email,
                password,
                returnSecureToken = true
            });

        string idToken =
            loginResponse.GetProperty("idToken").GetString()!;

        string refreshToken =
            loginResponse.GetProperty("refreshToken").GetString()!;

        string userId =
            loginResponse.GetProperty("localId").GetString()!;

        var accountResponse = await PostAsync(
            $"{AuthUrl}:lookup?key={Key}",
            new { idToken });

        var user = accountResponse.GetProperty("users")[0];

        bool emailVerified =
            user.GetProperty("emailVerified").GetBoolean();

        if (!emailVerified)
        {
            throw new Exception(
                "Please verify your email before logging in.");
        }

        return new AuthUser
        {
            UserId = userId,
            Email = email,
            IdToken = idToken,
            RefreshToken = refreshToken
        };
    }

    private static async Task<JsonElement> PostAsync(
        string url,
        object data)
    {
        string json = JsonSerializer.Serialize(data);

        using var content = new StringContent(
            json,
            Encoding.UTF8,
            "application/json");

        using var response = await http.PostAsync(url, content);

        string responseText =
            await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(responseText);

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception(
                GetErrorMessage(responseText));
        }

        return document.RootElement.Clone();
    }

    private static string GetErrorMessage(string responseText)
    {
        try
        {
            using var document = JsonDocument.Parse(responseText);

            if (document.RootElement.TryGetProperty(
                "error", out var error))
            {
                if (error.TryGetProperty(
                    "message", out var message))
                {
                    return message.GetString()
                        ?? "Firebase request failed.";
                }
            }
        }
        catch
        {
            // Use the fallback below.
        }

        return "Firebase request failed. Please try again.";
    }
}

public class AuthUser
{
    public string UserId { get; set; } = "";
    public string Email { get; set; } = "";
    public string IdToken { get; set; } = "";
    public string RefreshToken { get; set; } = "";
}
