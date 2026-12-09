
using System.Net.Http.Headers;
using System.Text.Json;

namespace MagungaHigh;

public class CommunityUploadService
{
    private static readonly HttpClient http = new();

    private const string CloudName = "kvw56gnz";

    private const string ImageUploadPreset =
        "zenova_community_images_unsigned";

    private const string FileUploadPreset =
        "zenova_community_files_unsigned";

    private const long MaxFileSize = 10 * 1024 * 1024;

    private static readonly string[] ImageExtensions =
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private static readonly string[] DocumentExtensions =
    {
        ".pdf", ".doc", ".docx",
        ".xls", ".xlsx", ".ppt", ".pptx",
        ".txt"
    };

    public async Task<string> UploadAttachmentAsync(
        byte[] data,
        string fileName,
        bool isImage)
    {
        if (data == null || data.Length == 0)
            throw new Exception("The selected file is empty.");

        if (data.Length > MaxFileSize)
            throw new Exception("Each attachment must be 10 MB or smaller.");

        string extension =
            Path.GetExtension(fileName).ToLowerInvariant();

        if (isImage && !ImageExtensions.Contains(extension))
            throw new Exception("Unsupported image format.");

        if (!isImage && !DocumentExtensions.Contains(extension))
            throw new Exception("Unsupported document format.");

        string uploadPreset = isImage
            ? ImageUploadPreset
            : FileUploadPreset;

        string resourceType = isImage ? "image" : "raw";

        string contentType = GetContentType(extension);

        using var form = new MultipartFormDataContent();

        form.Add(
            new StringContent(uploadPreset),
            "upload_preset");

        var fileContent = new ByteArrayContent(data);

        fileContent.Headers.ContentType =
            new MediaTypeHeaderValue(contentType);

        form.Add(
            fileContent,
            "file",
            fileName);

        string uploadUrl =
            $"https://api.cloudinary.com/v1_1/{CloudName}/{resourceType}/upload";

        using var response =
            await http.PostAsync(uploadUrl, form);

        string responseText =
            await response.Content.ReadAsStringAsync();

        using var document =
            JsonDocument.Parse(responseText);

        if (!response.IsSuccessStatusCode)
        {
            string errorMessage = "Attachment upload failed.";

            if (document.RootElement.TryGetProperty(
                "error", out var error) &&
                error.TryGetProperty(
                    "message", out var message))
            {
                errorMessage =
                    message.GetString() ?? errorMessage;
            }

            throw new Exception(errorMessage);
        }

        if (!document.RootElement.TryGetProperty(
            "secure_url", out var secureUrl))
        {
            throw new Exception(
                "Cloudinary did not return the attachment URL.");
        }

        string? resultUrl = secureUrl.GetString();

        if (string.IsNullOrWhiteSpace(resultUrl))
            throw new Exception("The uploaded file URL is empty.");

        return resultUrl;
    }

    private static string GetContentType(string extension)
    {
        return extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".pdf" => "application/pdf",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xls" => "application/vnd.ms-excel",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".ppt" => "application/vnd.ms-powerpoint",
            ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            ".txt" => "text/plain",
            _ => "application/octet-stream"
        };
    }
}
