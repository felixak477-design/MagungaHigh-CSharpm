using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace MagungaHigh;

public class FirebaseAuthService
{
    private static readonly HttpClient http = new();

    private static string ApiUrl =>
        "https://identitytoolkit.googleapis.com/v1/accounts";

    private static string Key =>
        FirebaseConfig.ApiKey;

    public async Task<AuthUser> RegisterAsync(
        string email,
        string password)
    {
        var url = $"{ApiUrl}:signUp?key={Key}";

        var data = new
        {
            email,
            password,
            returnSecureToken = true
        };

        var response = await PostAsync(url, data);

        string idToken =
            response.GetProperty("idToken").GetString()!;

        string refreshToken =
            response.GetProperty("refreshToken").GetString()!;

        string userId =
            response.GetProperty("localId").GetString()!;

        await SendVerificationEmailAsync(idToken);

        return new AuthUser
        {
            UserId = userId,
            Email = email,
            IdToken = idToken,
            RefreshToken = refreshToken
        };
    }

    public async Task SendVerificationEmailAsync(
        string idToken)
    {
        var url = $"{ApiUrl}:sendOobCode?key={Key}";

        var data = new
        {
            requestType = "VERIFY_EMAIL",
            idToken
        };

        await PostAsync(url, data);
    }

    public async Task<AuthUser> LoginAsync(
        string email,
        string password)
    {
        var url = $"{ApiUrl}:signInWithPassword?key={Key}";

        var data = new
        {
            email,
            password,
            returnSecureToken = true
        };

        var loginResponse = await PostAsync(url, data);

        string idToken =
            loginResponse.GetProperty("idToken").GetString()!;

        string refreshToken =
            loginResponse.GetProperty("refreshToken").GetString()!;

        string userId =
            loginResponse.GetProperty("localId").GetString()!;

        var lookupUrl = $"{ApiUrl}:lookup?key={Key}";

        var accountResponse = await PostAsync(
            lookupUrl,
            new { idToken });

        var user = accountResponse.GetProperty("users")[0];

        bool emailVerified =
            user.GetProperty("emailVerified").GetBoolean();

        if (!emailVerified)
        {
            throw new Exception(
                "Your email is not verified. Open the verification email before logging in.");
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
            string message = "Firebase authentication failed.";

            if (document.RootElement.TryGetProperty(
                "error", out var error) &&
                error.TryGetProperty(
                    "message", out var errorMessage))
            {
                message = errorMessage.GetString() ?? message;
            }

            throw new Exception(message);
        }

        return document.RootElement.Clone();
    }
}

public class AuthUser
{
    public string UserId { get; set; } = "";
    public string Email { get; set; } = "";
    public string IdToken { get; set; } = "";
    public string RefreshToken { get; set; } = "";
}
