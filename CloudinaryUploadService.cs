
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Maui.Media;

namespace MagungaHigh;

public class CloudinaryUploadService
{
    private static readonly HttpClient http = new();

    private const string CloudName = "kvw56gnz";

    private const string ProfileUploadPreset =
        "zenova_profile_unsigned";

    private const string CoverUploadPreset =
        "zenova_cover_unsigned";

    private const long MaxImageSize = 3 * 1024 * 1024;

    public Task<string> UploadProfilePhotoAsync(FileResult photo)
    {
        return UploadImageAsync(photo, ProfileUploadPreset);
    }

    public Task<string> UploadCoverPhotoAsync(FileResult photo)
    {
        return UploadImageAsync(photo, CoverUploadPreset);
    }

    private async Task<string> UploadImageAsync(
        FileResult photo,
        string uploadPreset)
    {
        if (photo == null)
        {
            throw new Exception("Please select an image.");
        }

        string contentType =
            photo.ContentType?.ToLowerInvariant() ?? "";

        if (contentType != "image/jpeg" &&
            contentType != "image/png" &&
            contentType != "image/webp")
        {
            throw new Exception(
                "Only JPG, PNG and WebP images are allowed.");
        }

        await using var originalStream =
            await photo.OpenReadAsync();

        using var memoryStream = new MemoryStream();

        await originalStream.CopyToAsync(memoryStream);

        if (memoryStream.Length == 0 ||
            memoryStream.Length > MaxImageSize)
        {
            throw new Exception(
                "Each image must be larger than 0 bytes and no bigger than 3 MB.");
        }

        memoryStream.Position = 0;

        using var form = new MultipartFormDataContent();

        form.Add(
            new StringContent(uploadPreset),
            "upload_preset");

        var imageContent = new ByteArrayContent(
            memoryStream.ToArray());

        imageContent.Headers.ContentType =
            new MediaTypeHeaderValue(contentType);

        form.Add(
            imageContent,
            "file",
            photo.FileName);

        string url =
            $"https://api.cloudinary.com/v1_1/{CloudName}/image/upload";

        using var response = await http.PostAsync(url, form);

        string responseText =
            await response.Content.ReadAsStringAsync();

        using var document =
            JsonDocument.Parse(responseText);

        if (!response.IsSuccessStatusCode)
        {
            string message = "Photo upload failed.";

            if (document.RootElement.TryGetProperty(
                "error", out var error) &&
                error.TryGetProperty(
                    "message", out var errorMessage))
            {
                message = errorMessage.GetString() ?? message;
            }

            throw new Exception(message);
        }

        if (!document.RootElement.TryGetProperty(
            "secure_url", out var secureUrl))
        {
            throw new Exception(
                "Cloudinary did not return an image URL.");
        }

        string? imageUrl = secureUrl.GetString();

        if (string.IsNullOrWhiteSpace(imageUrl))
        {
            throw new Exception(
                "Cloudinary returned an empty image URL.");
        }

        return imageUrl;
    }
}
