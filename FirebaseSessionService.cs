using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace MagungaHigh;

public class FirebaseSessionService
{
    private static readonly HttpClient http = new();

    private const string RefreshTokenKey = "firebase_refresh_token";
    private const string UserIdKey = "firebase_user_id";
    private const string EmailKey = "firebase_user_email";
    private const string NicknameKey = "firebase_user_nickname";
    private const string ExpiryKey = "firebase_session_expiry";

    private static string RefreshUrl =>
        $"{FirebaseConfig.SecureTokenUrl}?key={FirebaseConfig.ApiKey}";

    // Save a successful login for up to 90 days.
    public async Task SaveSessionAsync(AuthUser user, string? nickname = null)
    {
        var expiry = DateTimeOffset.UtcNow.AddDays(90);

        await SecureStorage.Default.SetAsync(
            RefreshTokenKey, user.RefreshToken);

        await SecureStorage.Default.SetAsync(
            UserIdKey, user.UserId);

        await SecureStorage.Default.SetAsync(
            EmailKey, user.Email);

        if (!string.IsNullOrWhiteSpace(nickname))
        {
            await SecureStorage.Default.SetAsync(
                NicknameKey, nickname.Trim());
        }

        await SecureStorage.Default.SetAsync(
            ExpiryKey, expiry.ToString("O"));
    }

    // Get a fresh Firebase ID token using the saved refresh token.
    public async Task<string?> GetValidIdTokenAsync()
    {
        string? refreshToken =
            await SecureStorage.Default.GetAsync(RefreshTokenKey);

        string? expiryText =
            await SecureStorage.Default.GetAsync(ExpiryKey);

        if (string.IsNullOrWhiteSpace(refreshToken) ||
            string.IsNullOrWhiteSpace(expiryText))
        {
            return null;
        }

        if (!DateTimeOffset.TryParse(expiryText, out var expiry) ||
            DateTimeOffset.UtcNow >= expiry)
        {
            await ClearSessionAsync();
            return null;
        }

        var formData =
            "grant_type=refresh_token" +
            "&refresh_token=" +
            Uri.EscapeDataString(refreshToken);

        using var content = new StringContent(
            formData,
            Encoding.UTF8,
            "application/x-www-form-urlencoded");

        using var response =
            await http.PostAsync(RefreshUrl, content);

        string responseText =
            await response.Content.ReadAsStringAsync();

        using var document =
            JsonDocument.Parse(responseText);

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception(
                GetFirebaseError(document.RootElement));
        }

        var result = document.RootElement;

        string newIdToken =
            result.GetProperty("id_token").GetString()!;

        string newRefreshToken =
            result.GetProperty("refresh_token").GetString()!;

        // Firebase may issue a replacement refresh token.
        await SecureStorage.Default.SetAsync(
            RefreshTokenKey, newRefreshToken);

        return newIdToken;
    }

    public async Task<string> GetTokenOrEmptyAsync()
    {
        return await GetValidIdTokenAsync() ?? string.Empty;
    }

    public async Task<string?> GetUserIdAsync()
    {
        return await SecureStorage.Default.GetAsync(UserIdKey);
    }

    public async Task<string?> GetEmailAsync()
    {
        return await SecureStorage.Default.GetAsync(EmailKey);
    }

    public async Task<string> GetNicknameAsync()
    {
        string? nickname = await SecureStorage.Default.GetAsync(NicknameKey);
        if (!string.IsNullOrWhiteSpace(nickname))
            return nickname;

        string? email = await GetEmailAsync();
        if (!string.IsNullOrWhiteSpace(email) && email.Contains('@'))
            return email.Split('@')[0];

        return "Member";
    }

    // Manual logout or expired session.
    public async Task ClearSessionAsync()
    {
        SecureStorage.Default.Remove(RefreshTokenKey);
        SecureStorage.Default.Remove(UserIdKey);
        SecureStorage.Default.Remove(EmailKey);
        SecureStorage.Default.Remove(NicknameKey);
        SecureStorage.Default.Remove(ExpiryKey);
    }

    private static string GetFirebaseError(JsonElement root)
    {
        if (root.TryGetProperty("error", out var error))
        {
            if (error.TryGetProperty("message", out var message))
            {
                return message.GetString()
                    ?? "Your login session could not be refreshed.";
            }
        }

        return "Your login session could not be refreshed.";
    }
}
