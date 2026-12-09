
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using System.IO;

namespace MagungaHigh;

public class CommunityPostPage : ContentPage
{
    private readonly Color navy = Color.FromArgb("#10182B");
    private readonly Color gold = Color.FromArgb("#D4AF37");
    private readonly Color card = Color.FromArgb("#1C263A");

    private readonly Editor postEditor;
    private readonly Entry linkEntry;
    private readonly VerticalStackLayout attachmentList;

    private readonly List<Attachment> attachments = new();

    private readonly CommunityUploadService uploadService = new();
    private readonly CommunityPostService postService = new();

    private Button publishButton = null!;

    private const long MaxFileSize = 10 * 1024 * 1024;

    public CommunityPostPage()
    {
        Title = "Create Post";
        BackgroundColor = navy;

        postEditor = new Editor
        {
            Placeholder = "What's happening in your school community?",
            PlaceholderColor = Colors.LightGray,
            TextColor = Colors.White,
            BackgroundColor = card,
            HeightRequest = 130,
            AutoSize = EditorAutoSizeOption.TextChanges
        };

        linkEntry = new Entry
        {
            Placeholder = "Paste a website link (optional)",
            PlaceholderColor = Colors.LightGray,
            TextColor = Colors.White,
            BackgroundColor = card,
            Keyboard = Keyboard.Url
        };

        attachmentList = new VerticalStackLayout
        {
            Spacing = 12
        };

        var photoButton = MakeButton(
            "＋ Add Photos",
            card,
            Colors.White);

        photoButton.Clicked += AddPhoto;

        var documentButton = MakeButton(
            "＋ Add Documents / PDF",
            card,
            Colors.White);

        documentButton.Clicked += AddDocuments;

        publishButton = MakeButton(
            "PUBLISH POST",
            gold,
            Colors.Black);

        publishButton.Clicked += PublishPost;

        var layout = new VerticalStackLayout
        {
            Padding = 16,
            Spacing = 16,
            Children =
            {
                new Label
                {
                    Text = "Create something amazing",
                    FontSize = 23,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = gold
                },

                new Label
                {
                    Text = "Share updates, photos and learning materials.",
                    FontSize = 13,
                    TextColor = Colors.LightGray
                },

                new Label
                {
                    Text = "YOUR MESSAGE",
                    TextColor = gold,
                    FontAttributes = FontAttributes.Bold
                },

                postEditor,

                new Label
                {
                    Text = "ATTACHMENTS",
                    TextColor = gold,
                    FontAttributes = FontAttributes.Bold
                },

                photoButton,
                documentButton,

                attachmentList,

                new Label
                {
                    Text = "SHARE A LINK",
                    TextColor = gold,
                    FontAttributes = FontAttributes.Bold
                },

                linkEntry,

                publishButton
            }
        };

        Content = new ScrollView
        {
            Content = layout
        };
    }

    private Button MakeButton(
        string text,
        Color background,
        Color foreground)
    {
        return new Button
        {
            Text = text,
            BackgroundColor = background,
            TextColor = foreground,
            CornerRadius = 10,
            HeightRequest = 50,
            FontAttributes = FontAttributes.Bold
        };
    }

    private async void AddPhoto(object? sender, EventArgs e)
    {
        try
        {
            var file = await MediaPicker.Default.PickPhotoAsync();

            if (file == null)
                return;

            await AddAttachment(file);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Photo Error", ex.Message, "OK");
        }
    }

    private async void AddDocuments(object? sender, EventArgs e)
    {
        try
        {
            var files = await FilePicker.Default.PickMultipleAsync(
                new PickOptions
                {
                    PickerTitle = "Select documents or PDF files"
                });

            if (files == null)
                return;

            foreach (var file in files)
            {
                await AddAttachment(file);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("File Error", ex.Message, "OK");
        }
    }

    private async Task AddAttachment(FileResult file)
    {
        string extension = Path.GetExtension(file.FileName)
            .ToLowerInvariant();

        string[] allowed =
        {
            ".jpg", ".jpeg", ".png", ".webp",
            ".pdf", ".doc", ".docx",
            ".xls", ".xlsx", ".ppt", ".pptx",
            ".txt"
        };

        if (!allowed.Contains(extension))
        {
            await DisplayAlert(
                "Unsupported File",
                "This file type is not supported.",
                "OK");

            return;
        }

        if (attachments.Count >= 10)
        {
            await DisplayAlert(
                "Attachment Limit",
                "You can attach up to 10 files.",
                "OK");

            return;
        }

        using var input = await file.OpenReadAsync();
        using var memory = new MemoryStream();

        await input.CopyToAsync(memory);

        if (memory.Length == 0 || memory.Length > MaxFileSize)
        {
            await DisplayAlert(
                "File Size Error",
                "Each attachment must be larger than 0 bytes and no bigger than 10 MB.",
                "OK");

            return;
        }

        string actualExtension = Path.GetExtension(file.FileName)
            .ToLowerInvariant();

        bool isImage = new[]
        {
            ".jpg", ".jpeg", ".png", ".webp"
        }.Contains(actualExtension);

        attachments.Add(new Attachment
        {
            Name = file.FileName,
            Data = memory.ToArray(),
            IsImage = isImage,
            Extension = actualExtension
        });

        RefreshAttachments();
    }

    private void RefreshAttachments()
    {
        attachmentList.Children.Clear();

        foreach (var item in attachments.ToList())
        {
            var container = new VerticalStackLayout
            {
                Spacing = 8,
                Padding = 10,
                BackgroundColor = card
            };

            if (item.IsImage)
            {
                container.Children.Add(new Image
                {
                    Source = ImageSource.FromStream(
                        () => new MemoryStream(item.Data)),
                    Aspect = Aspect.AspectFit,
                    HeightRequest = 220
                });
            }
            else
            {
                container.Children.Add(new Label
                {
                    Text = GetFileIcon(item.Extension) + "  " + item.Name,
                    TextColor = Colors.White,
                    FontAttributes = FontAttributes.Bold,
                    FontSize = 14
                });
            }

            var removeButton = new Button
            {
                Text = "Remove attachment",
                BackgroundColor = Colors.Transparent,
                TextColor = Color.FromArgb("#FF7777"),
                FontSize = 12
            };

            removeButton.Clicked += (s, e) =>
            {
                attachments.Remove(item);
                RefreshAttachments();
            };

            container.Children.Add(removeButton);
            attachmentList.Children.Add(container);
        }
    }

    private string GetFileIcon(string extension)
    {
        if (extension == ".pdf")
            return "📕";

        if (extension == ".doc" || extension == ".docx")
            return "📘";

        if (extension == ".xls" || extension == ".xlsx")
            return "📗";

        if (extension == ".ppt" || extension == ".pptx")
            return "📙";

        return "📄";
    }

    private async void PublishPost(object? sender, EventArgs e)
    {
        string message = postEditor.Text?.Trim() ?? "";
        string link = linkEntry.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(message)
            && attachments.Count == 0
            && string.IsNullOrWhiteSpace(link))
        {
            await DisplayAlert(
                "Empty Post",
                "Add a message, attachment or link first.",
                "OK");

            return;
        }

        if (!string.IsNullOrWhiteSpace(link))
        {
            if (!Uri.TryCreate(link, UriKind.Absolute, out Uri? uri)
                || (uri.Scheme != Uri.UriSchemeHttps
                    && uri.Scheme != Uri.UriSchemeHttp))
            {
                await DisplayAlert(
                    "Invalid Link",
                    "Enter a valid HTTP or HTTPS website link.",
                    "OK");

                return;
            }
        }

        publishButton.IsEnabled = false;
        publishButton.Text = "UPLOADING...";

        try
        {
            List<string> attachmentUrls = new();
            List<string> attachmentNames = new();

            for (int i = 0; i < attachments.Count; i++)
            {
                var item = attachments[i];

                publishButton.Text =
                    $"UPLOADING {i + 1}/{attachments.Count}...";

                string uploadedUrl =
                    await uploadService.UploadAttachmentAsync(
                        item.Data,
                        item.Name,
                        item.IsImage);

                attachmentUrls.Add(uploadedUrl);
                attachmentNames.Add(item.Name);
            }

            publishButton.Text = "SAVING POST...";

            string postId = await postService.PublishPostAsync(
                message,
                link,
                attachmentUrls,
                attachmentNames);

            await DisplayAlert(
                "Post Published",
                "Your post has been successfully published.",
                "OK");

            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Publishing Failed",
                ex.Message,
                "OK");
        }
        finally
        {
            publishButton.IsEnabled = true;
            publishButton.Text = "PUBLISH POST";
        }
    }

    private class Attachment
    {
        public string Name { get; set; } = "";
        public byte[] Data { get; set; } = Array.Empty<byte>();
        public bool IsImage { get; set; }
        public string Extension { get; set; } = "";
    }
}
