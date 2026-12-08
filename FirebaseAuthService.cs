using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace MagungaHigh;

public class FirebaseAuthService
{
    private static readonly HttpClient http = new();

    private const string AuthUrl =
        "https://identitytoolkit.googleapis.com/v1/";

    private const string FirestoreUrl =
        "https://firestore.googleapis.com/v1/projects/";

    public async Task<AuthUser> RegisterAsync(
        string email,
        string password)
    {
        string url =
            $"{AuthUrl}accounts:signUp?key={FirebaseConfig.ApiKey}";

        using var result = await PostAsync(url, new
        {
            email,
            password,
            returnSecureToken = true
        });

        string idToken =
            result.RootElement.GetProperty("idToken").GetString()!;

        string userId =
            result.RootElement.GetProperty("localId").GetString()!;

        string refreshToken =
            result.RootElement.GetProperty("refreshToken").GetString()!;

        await SendVerificationEmailAsync(idToken);

        return new AuthUser
        {
            UserId = userId,
            Email = email,
            IdToken = idToken,
            RefreshToken = refreshToken
        };
    }

    public async Task SendVerificationEmailAsync(string idToken)
    {
        string url =
            $"{AuthUrl}accounts:sendOobCode?key={FirebaseConfig.ApiKey}";

        using var result = await PostAsync(url, new
        {
            requestType = "VERIFY_EMAIL",
            idToken
        });
    }

    public async Task<AuthUser> RegisterMemberAsync(
        string realName,
        string username,
        string nickname,
        string email,
        string phone,
        DateTime dateOfBirth,
        string institutionName,
        string institutionType,
        string photoURL,
        string coverPhotoURL,
        string password)
    {
        ValidateCloudinaryUrl(photoURL, "profile picture");
        ValidateCloudinaryUrl(coverPhotoURL, "cover photo");

        AuthUser user = await RegisterAsync(email, password);

        try
        {
            string createdAt = DateTime.UtcNow.ToString("O");

            var privateFields = new Dictionary<string, object>
            {
                ["realName"] = StringField(realName),
                ["username"] = StringField(username.Trim().ToLowerInvariant()),
                ["nickname"] = StringField(nickname),
                ["email"] = StringField(email),
                ["phone"] = StringField(phone),
                ["dateOfBirth"] = StringField(
                    dateOfBirth.ToString("yyyy-MM-dd")),
                ["institutionName"] = StringField(institutionName),
                ["institutionType"] = StringField(institutionType),
                ["photoURL"] = StringField(photoURL),
                ["coverPhotoURL"] = StringField(coverPhotoURL),
                ["role"] = StringField("member"),
                ["status"] = StringField("approved"),
                ["createdAt"] = TimestampField(createdAt)
            };

            var publicFields = new Dictionary<string, object>
            {
                ["nickname"] = StringField(nickname),
                ["institutionName"] = StringField(institutionName),
                ["institutionType"] = StringField(institutionType),
                ["photoURL"] = StringField(photoURL),
                ["coverPhotoURL"] = StringField(coverPhotoURL),
                ["createdAt"] = TimestampField(createdAt)
            };

            await SaveFirestoreDocumentAsync(
                "users",
                user.UserId,
                privateFields,
                user.IdToken);

            await SaveFirestoreDocumentAsync(
                "publicProfiles",
                user.UserId,
                publicFields,
                user.IdToken);

            return user;
        }
        catch
        {
            // Do not leave the newly created account signed in.
            // The user can contact support if account creation
            // needs manual cleanup after a failed Firestore write.
            throw;
        }
    }

    public async Task<AuthUser> LoginAsync(
        string email,
        string password)
    {
        string url =
            $"{AuthUrl}accounts:signInWithPassword?key={FirebaseConfig.ApiKey}";

        using var result = await PostAsync(url, new
        {
            email,
            password,
            returnSecureToken = true
        });

        string idToken =
            result.RootElement.GetProperty("idToken").GetString()!;

        string userId =
            result.RootElement.GetProperty("localId").GetString()!;

        string refreshToken =
            result.RootElement.GetProperty("refreshToken").GetString()!;

        string lookupUrl =
            $"{AuthUrl}accounts:lookup?key={FirebaseConfig.ApiKey}";

        using var lookup = await PostAsync(lookupUrl, new
        {
            idToken
        });

        var users = lookup.RootElement.GetProperty("users");

        bool emailVerified =
            users[0].GetProperty("emailVerified").GetBoolean();

        if (!emailVerified)
        {
            throw new Exception(
                "Please verify your email address before logging in.");
        }

        return new AuthUser
        {
            UserId = userId,
            Email = email,
            IdToken = idToken,
            RefreshToken = refreshToken
        };
    }

    private async Task SaveFirestoreDocumentAsync(
        string collection,
        string userId,
        Dictionary<string, object> fields,
        string idToken)
    {
        string url =
            $"{FirestoreUrl}{FirebaseConfig.ProjectId}" +
            "/databases/(default)/documents/" +
            $"{collection}/{Uri.EscapeDataString(userId)}";

        var body = new
        {
            fields
        };

        string json = JsonSerializer.Serialize(body);

        using var request = new HttpRequestMessage(
            HttpMethod.Patch,
            url);

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", idToken);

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
                GetErrorMessage(responseText,
                "Could not save your profile."));
        }
    }

    private static object StringField(string value)
    {
        return new
        {
            stringValue = value
        };
    }

    private static object TimestampField(string value)
    {
        return new
        {
            timestampValue = value
        };
    }

    private static void ValidateCloudinaryUrl(
        string imageUrl,
        string imageName)
    {
        if (!Uri.TryCreate(
            imageUrl,
            UriKind.Absolute,
            out Uri? uri))
        {
            throw new Exception(
                $"The {imageName} URL is invalid.");
        }

        if (uri.Scheme != Uri.UriSchemeHttps ||
            uri.Host != "res.cloudinary.com" ||
            !uri.AbsolutePath.StartsWith(
                $"/{CloudinaryCloudName()}/image/upload/"))
        {
            throw new Exception(
                $"The {imageName} must be uploaded to our Cloudinary account.");
        }
    }

    private static string CloudinaryCloudName()
    {
        return "kvw56gnz";
    }

    private static async Task<JsonDocument> PostAsync(
        string url,
        object data)
    {
        string json = JsonSerializer.Serialize(data);

        using var content = new StringContent(
            json,
            Encoding.UTF8,
            "application/json");

        using var response =
            await http.PostAsync(url, content);

        string responseText =
            await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception(
                GetErrorMessage(
                    responseText,
                    "Firebase request failed."));
        }

        return JsonDocument.Parse(responseText);
    }

    private static string GetErrorMessage(
        string responseText,
        string fallback)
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
                    return message.GetString() ?? fallback;
                }
            }
        }
        catch
        {
            // Use the fallback message if the response
            // is not valid JSON.
        }

        return fallback;
    }
}

public class AuthUser
{
    public string UserId { get; set; } = "";
    public string Email { get; set; } = "";
    public string IdToken { get; set; } = "";
    public string RefreshToken { get; set; } = "";
}
