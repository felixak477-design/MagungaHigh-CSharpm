
using Microsoft.Maui.Controls;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Media;
using Microsoft.Maui.Storage;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace MagungaHigh;

// INLINE COMMENTS PANEL
public class CommunityCommentsPanel : ContentView
{
    private readonly Color navy = Color.FromArgb("#10182B");
    private readonly Color gold = Color.FromArgb("#D4AF37");
    private readonly Color cardColor = Color.FromArgb("#1C263A");
    private readonly Color muted = Color.FromArgb("#AAB3C2");

    private readonly CommunityPostItem post;
    private readonly CommunityPostService postService = new();
    private readonly CommunityUploadService uploadService = new();

    private readonly VerticalStackLayout commentsContainer;
    private readonly VerticalStackLayout attachmentsContainer;
    private readonly Entry commentEntry;
    private readonly Button sendButton;
    private readonly Button seeMoreButton;

    private readonly List<PendingAttachment> pendingAttachments = new();
    private List<CommunityCommentItem> loadedComments = new();

    private readonly Func<Task>? onCommentsChanged;

    private bool isLoading;
    private bool isSending;
    private bool isInitialized;
    private bool showAllComments;

    public CommunityCommentsPanel(
        CommunityPostItem post,
        Func<Task>? onCommentsChanged = null)
    {
        this.post = post;
        this.onCommentsChanged = onCommentsChanged;

        BackgroundColor = navy;
        IsVisible = false;

        commentsContainer = new VerticalStackLayout
        {
            Spacing = 12
        };

        attachmentsContainer = new VerticalStackLayout
        {
            Spacing = 6
        };

        commentEntry = new Entry
        {
            Placeholder = "Write a comment...",
            PlaceholderColor = muted,
            TextColor = Colors.White,
            BackgroundColor = cardColor,
            HorizontalOptions = LayoutOptions.Fill
        };

        sendButton = new Button
        {
            Text = "SEND",
            BackgroundColor = gold,
            TextColor = Colors.Black,
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 9,
            WidthRequest = 90
        };

        seeMoreButton = new Button
        {
            Text = "SEE MORE COMMENTS",
            BackgroundColor = cardColor,
            TextColor = gold,
            CornerRadius = 8,
            FontAttributes = FontAttributes.Bold,
            FontSize = 12,
            HorizontalOptions = LayoutOptions.Fill
        };

        seeMoreButton.Clicked += (s, e) =>
        {
            showAllComments = true;
            RenderLoadedComments();
        };

        var photoButton = new Button
        {
            Text = "＋ Photo",
            BackgroundColor = cardColor,
            TextColor = gold,
            CornerRadius = 8
        };

        photoButton.Clicked += async (s, e) =>
            await PickPhotoAsync();

        var fileButton = new Button
        {
            Text = "＋ Document",
            BackgroundColor = cardColor,
            TextColor = Colors.White,
            CornerRadius = 8
        };

        fileButton.Clicked += async (s, e) =>
            await PickDocumentsAsync();

        sendButton.Clicked += async (s, e) =>
            await SendCommentAsync();

        var composer = new VerticalStackLayout
        {
            BackgroundColor = Color.FromArgb("#172239"),
            Padding = 12,
            Spacing = 9,
            Children =
            {
                new Label
                {
                    Text = "ADD A COMMENT",
                    TextColor = gold,
                    FontSize = 13,
                    FontAttributes = FontAttributes.Bold
                },
                commentEntry,
                new HorizontalStackLayout
                {
                    Spacing = 8,
                    Children =
                    {
                        photoButton,
                        fileButton
                    }
                },
                attachmentsContainer,
                sendButton
            }
        };

        Content = new VerticalStackLayout
        {
            Spacing = 12,
            Padding = new Thickness(10, 12),
            Children =
            {
                new BoxView
                {
                    HeightRequest = 1,
                    BackgroundColor = Color.FromArgb("#344158")
                },
                new Label
                {
                    Text = "COMMENTS",
                    TextColor = gold,
                    FontSize = 15,
                    FontAttributes = FontAttributes.Bold
                },
                commentsContainer,
                seeMoreButton,
                composer
            }
        };

        seeMoreButton.IsVisible = false;
    }

    // CALL THIS WHEN THE COMMENTS PANEL IS FIRST OPENED
    public async Task InitializeAsync()
    {
        if (isInitialized)
            return;

        isInitialized = true;
        await LoadCommentsAsync();
    }

    // RELOAD COMMENTS WITHOUT RELOADING THE FEED
    public async Task RefreshCommentsAsync()
    {
        await LoadCommentsAsync();
    }

    // LOAD COMMENTS
    private async Task LoadCommentsAsync()
    {
        if (isLoading)
            return;

        isLoading = true;
        commentsContainer.Children.Clear();
        seeMoreButton.IsVisible = false;

        commentsContainer.Children.Add(new ActivityIndicator
        {
            IsRunning = true,
            Color = gold,
            HorizontalOptions = LayoutOptions.Center
        });

        try
        {
            loadedComments =
                await postService.GetCommentsAsync(post.PostId);

            if (loadedComments == null)
                loadedComments = new List<CommunityCommentItem>();

            RenderLoadedComments();

            if (onCommentsChanged != null)
                await onCommentsChanged();
        }
        catch (Exception ex)
        {
            commentsContainer.Children.Clear();

            commentsContainer.Children.Add(new Label
            {
                Text = "Could not load comments: " + ex.Message,
                TextColor = Color.FromArgb("#FF7777"),
                FontSize = 12
            });

            var retry = new Button
            {
                Text = "TRY AGAIN",
                BackgroundColor = gold,
                TextColor = Colors.Black
            };

            retry.Clicked += async (s, e) =>
                await LoadCommentsAsync();

            commentsContainer.Children.Add(retry);
        }
        finally
        {
            isLoading = false;
        }
    }

    // SHOW FIRST FIVE COMMENTS, THEN ALLOW EXPANSION
    private void RenderLoadedComments()
    {
        commentsContainer.Children.Clear();

        if (loadedComments.Count == 0)
        {
            commentsContainer.Children.Add(new Label
            {
                Text = "No comments yet. Start the conversation.",
                TextColor = muted,
                HorizontalTextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 15)
            });

            seeMoreButton.IsVisible = false;
            return;
        }

        int visibleCount = showAllComments
            ? loadedComments.Count
            : Math.Min(5, loadedComments.Count);

        for (int i = 0; i < visibleCount; i++)
        {
            commentsContainer.Children.Add(
                BuildComment(loadedComments[i]));
        }

        int remaining = loadedComments.Count - visibleCount;

        if (!showAllComments && remaining > 0)
        {
            seeMoreButton.Text =
                $"SEE MORE COMMENTS ({remaining})";

            seeMoreButton.IsVisible = true;
        }
        else
        {
            seeMoreButton.IsVisible = false;
        }
    }

    // BUILD COMMENT CARD
    private View BuildComment(CommunityCommentItem comment)
    {
        var layout = new VerticalStackLayout
        {
            Spacing = 8,
            Padding = 11
        };

        layout.Children.Add(new Label
        {
            Text = comment.Nickname,
            TextColor = gold,
            FontSize = 14,
            FontAttributes = FontAttributes.Bold
        });

        layout.Children.Add(new Label
        {
            Text = FormatTime(comment.CreatedAt),
            TextColor = muted,
            FontSize = 10
        });

        if (!string.IsNullOrWhiteSpace(comment.Text))
        {
            layout.Children.Add(new Label
            {
                Text = comment.Text,
                TextColor = Colors.White,
                FontSize = 14,
                LineBreakMode = LineBreakMode.WordWrap
            });
        }

        for (int i = 0; i < comment.AttachmentUrls.Count; i++)
        {
            string url = comment.AttachmentUrls[i];

            string name = i < comment.AttachmentNames.Count
                ? comment.AttachmentNames[i]
                : "Attachment";

            string type = i < comment.AttachmentTypes.Count
                ? comment.AttachmentTypes[i]
                : "document";

            if (!Uri.TryCreate(
                url,
                UriKind.Absolute,
                out Uri? attachmentUri))
            {
                continue;
            }

            if (type == "image")
            {
                var image = new Image
                {
                    Source = ImageSource.FromUri(attachmentUri),
                    Aspect = Aspect.AspectFit,
                    HeightRequest = 190,
                    HorizontalOptions = LayoutOptions.Fill
                };

                var tap = new TapGestureRecognizer();

                tap.Tapped += async (s, e) =>
                {
                    try
                    {
                        await Launcher.Default.OpenAsync(
                            attachmentUri);
                    }
                    catch
                    {
                        await ShowAlertAsync(
                            "Image",
                            "Could not open this image.");
                    }
                };

                image.GestureRecognizers.Add(tap);
                layout.Children.Add(image);
            }
            else
            {
                var openButton = new Button
                {
                    Text = "📄 " + name + " · Open",
                    BackgroundColor = Color.FromArgb("#26354D"),
                    TextColor = Colors.White,
                    CornerRadius = 8
                };

                openButton.Clicked += async (s, e) =>
                {
                    try
                    {
                        await Launcher.Default.OpenAsync(
                            attachmentUri);
                    }
                    catch
                    {
                        await ShowAlertAsync(
                            "Document",
                            "Could not open this document.");
                    }
                };

                layout.Children.Add(openButton);
            }
        }

        return new Frame
        {
            BackgroundColor = cardColor,
            BorderColor = Color.FromArgb("#344158"),
            CornerRadius = 10,
            Padding = 0,
            HasShadow = false,
            Content = layout
        };
    }

    // PICK PHOTO
    private async Task PickPhotoAsync()
    {
        if (pendingAttachments.Count >= 5)
        {
            await ShowAlertAsync(
                "Attachment limit",
                "A comment can have up to 5 attachments.");
            return;
        }

        try
        {
            FileResult? file =
                await MediaPicker.Default.PickPhotoAsync();

            if (file == null)
                return;

            await AddPendingFileAsync(file, true);
        }
        catch (Exception ex)
        {
            await ShowAlertAsync("Photo", ex.Message);
        }
    }

    // PICK DOCUMENTS
    private async Task PickDocumentsAsync()
    {
        if (pendingAttachments.Count >= 5)
        {
            await ShowAlertAsync(
                "Attachment limit",
                "A comment can have up to 5 attachments.");
            return;
        }

        try
        {
            var files = await FilePicker.Default.PickMultipleAsync(
                new PickOptions
                {
                    PickerTitle = "Select documents"
                });

            if (files == null)
                return;

            foreach (FileResult file in files)
            {
                if (pendingAttachments.Count >= 5)
                    break;

                await AddPendingFileAsync(file, false);
            }
        }
        catch (Exception ex)
        {
            await ShowAlertAsync("Documents", ex.Message);
        }
    }

    // READ AND VALIDATE SELECTED FILE
    private async Task AddPendingFileAsync(
        FileResult file,
        bool isImage)
    {
        string name = Path.GetFileName(file.FileName);

        string extension =
            Path.GetExtension(name).ToLowerInvariant();

        string[] imageExtensions =
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        string[] documentExtensions =
        {
            ".pdf", ".doc", ".docx",
            ".xls", ".xlsx", ".ppt", ".pptx",
            ".txt"
        };

        if (isImage && !imageExtensions.Contains(extension))
        {
            await ShowAlertAsync(
                "Unsupported image",
                "Choose JPG, PNG or WebP images.");
            return;
        }

        if (!isImage && !documentExtensions.Contains(extension))
        {
            await ShowAlertAsync(
                "Unsupported document",
                "This document format is not supported.");
            return;
        }

        using Stream stream = await file.OpenReadAsync();
        using MemoryStream memory = new();

        await stream.CopyToAsync(memory);

        byte[] data = memory.ToArray();

        if (data.Length == 0)
            throw new Exception("The selected file is empty.");

        if (data.Length > 10 * 1024 * 1024)
        {
            await ShowAlertAsync(
                "File too large",
                "Each attachment must be 10 MB or smaller.");
            return;
        }

        pendingAttachments.Add(new PendingAttachment
        {
            Name = name,
            Data = data,
            IsImage = isImage
        });

        RefreshAttachmentPreview();
    }

    // SHOW SELECTED FILES
    private void RefreshAttachmentPreview()
    {
        attachmentsContainer.Children.Clear();

        for (int i = 0; i < pendingAttachments.Count; i++)
        {
            int index = i;
            PendingAttachment item = pendingAttachments[i];

            var removeButton = new Button
            {
                Text = "✕",
                WidthRequest = 40,
                BackgroundColor = Color.FromArgb("#542D39"),
                TextColor = Colors.White
            };

            removeButton.Clicked += (s, e) =>
            {
                if (index < pendingAttachments.Count)
                {
                    pendingAttachments.RemoveAt(index);
                    RefreshAttachmentPreview();
                }
            };

            attachmentsContainer.Children.Add(
                new HorizontalStackLayout
                {
                    Spacing = 8,
                    Children =
                    {
                        new Label
                        {
                            Text = (item.IsImage ? "🖼 " : "📄 ")
                                + item.Name,
                            TextColor = Colors.White,
                            VerticalTextAlignment = TextAlignment.Center,
                            HorizontalOptions = LayoutOptions.FillAndExpand
                        },
                        removeButton
                    }
                });
        }
    }

    // SEND COMMENT
    private async Task SendCommentAsync()
    {
        if (isSending)
            return;

        string text = commentEntry.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(text) &&
            pendingAttachments.Count == 0)
        {
            await ShowAlertAsync(
                "Empty comment",
                "Write something or attach a file.");
            return;
        }

        isSending = true;
        sendButton.IsEnabled = false;
        sendButton.Text = "SENDING...";

        try
        {
            List<string> urls = new();
            List<string> names = new();
            List<string> types = new();

            foreach (PendingAttachment item in pendingAttachments)
            {
                string url =
                    await uploadService.UploadAttachmentAsync(
                        item.Data,
                        item.Name,
                        item.IsImage);

                urls.Add(url);
                names.Add(item.Name);
                types.Add(item.IsImage ? "image" : "document");
            }

            await postService.AddCommentAsync(
                post.PostId,
                text,
                urls,
                names,
                types);

            commentEntry.Text = "";
            pendingAttachments.Clear();
            RefreshAttachmentPreview();

            // Keep the expanded state if the user had opened all comments.
            await LoadCommentsAsync();

            if (onCommentsChanged != null)
                await onCommentsChanged();
        }
        catch (Exception ex)
        {
            await ShowAlertAsync(
                "Comment failed",
                ex.Message);
        }
        finally
        {
            isSending = false;
            sendButton.IsEnabled = true;
            sendButton.Text = "SEND";
        }
    }

    private async Task ShowAlertAsync(
        string title,
        string message)
    {
        Page? page = Application.Current?.MainPage;

        if (page != null)
        {
            await page.DisplayAlert(title, message, "OK");
        }
    }

    private string FormatTime(DateTimeOffset date)
    {
        if (date == DateTimeOffset.MinValue)
            return "Recently";

        TimeSpan difference =
            DateTimeOffset.UtcNow - date.ToUniversalTime();

        if (difference.TotalMinutes < 1)
            return "Just now";

        if (difference.TotalMinutes < 60)
            return $"{(int)difference.TotalMinutes} min ago";

        if (difference.TotalHours < 24)
            return $"{(int)difference.TotalHours} hours ago";

        if (difference.TotalDays < 7)
            return $"{(int)difference.TotalDays} days ago";

        return date.ToLocalTime().ToString("dd MMM yyyy");
    }

    private class PendingAttachment
    {
        public string Name { get; set; } = "";
        public byte[] Data { get; set; } = Array.Empty<byte>();
        public bool IsImage { get; set; }
    }
}

// COMPATIBILITY PAGE FOR ANY EXISTING PAGE-BASED REFERENCES
public class CommunityCommentsPage : ContentPage
{
    private readonly CommunityCommentsPanel panel;

    public CommunityCommentsPage(CommunityPostItem post)
    {
        Title = "Comments";
        BackgroundColor = Color.FromArgb("#10182B");

        panel = new CommunityCommentsPanel(post)
        {
            IsVisible = true
        };

        Content = new ScrollView
        {
            Content = panel
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await panel.InitializeAsync();
    }
}
