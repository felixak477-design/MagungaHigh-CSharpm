using Microsoft.Maui.Controls;
using Microsoft.Maui.ApplicationModel;

namespace MagungaHigh;

public class CommunityPage : ContentPage
{
    private readonly Color navy = Color.FromArgb("#101820");
    private readonly Color gold = Color.FromArgb("#D4AF37");
    private readonly Color muted = Color.FromArgb("#AAB3C2");

    private readonly VerticalStackLayout feed;
    private readonly CommunityPostService postService = new();

    private bool isLoading;

    public CommunityPage()
    {
        Title = "Community";
        BackgroundColor = navy;

        feed = new VerticalStackLayout
        {
            Spacing = 0,
            Padding = new Thickness(16, 12)
        };

        feed.Children.Add(BuildHeader());
        feed.Children.Add(BuildCreatePost());
        feed.Children.Add(BuildFeedTitle());

        Content = new ScrollView
        {
            Content = feed
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await LoadPostsAsync();
    }

    private View BuildHeader()
    {
        return new VerticalStackLayout
        {
            Spacing = 5,
            Padding = new Thickness(0, 8, 0, 18),
            Children =
            {
                new Label
                {
                    Text = "Community",
                    FontSize = 27,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = gold
                },

                new Label
                {
                    Text = "Connect. Share. Learn. Grow.",
                    FontSize = 13,
                    TextColor = muted
                }
            }
        };
    }

    private View BuildCreatePost()
    {
        var createButton = new Button
        {
            Text = "＋  What's on your mind?",
            BackgroundColor = Color.FromArgb("#202B3A"),
            TextColor = Colors.White,
            FontSize = 15,
            HorizontalOptions = LayoutOptions.Fill,
            CornerRadius = 12,
            HeightRequest = 55
        };

        createButton.Clicked += async (s, e) =>
        {
            await Navigation.PushAsync(new CommunityPostPage());
        };

        var attachmentActions = new HorizontalStackLayout
        {
            Spacing = 20,
            Padding = new Thickness(5, 10),
            Children =
            {
                new Label
                {
                    Text = "📷 Photo",
                    TextColor = Color.FromArgb("#65C98A"),
                    FontSize = 13
                },

                new Label
                {
                    Text = "📄 Document",
                    TextColor = Color.FromArgb("#69A9F5"),
                    FontSize = 13
                },

                new Label
                {
                    Text = "🔗 Link",
                    TextColor = gold,
                    FontSize = 13
                }
            }
        };

        return new VerticalStackLayout
        {
            Spacing = 2,
            Children =
            {
                createButton,
                attachmentActions
            }
        };
    }

    private View BuildFeedTitle()
    {
        return new Label
        {
            Text = "LATEST POSTS",
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            TextColor = gold,
            Margin = new Thickness(0, 25, 0, 15)
        };
    }

    private async Task LoadPostsAsync()
    {
        if (isLoading)
            return;

        isLoading = true;

        feed.Children.Clear();

        feed.Children.Add(BuildHeader());
        feed.Children.Add(BuildCreatePost());
        feed.Children.Add(BuildFeedTitle());

        var loadingLabel = new Label
        {
            Text = "Loading community posts...",
            TextColor = muted,
            FontSize = 14,
            Margin = new Thickness(0, 20)
        };

        feed.Children.Add(loadingLabel);

        try
        {
            List<CommunityPostItem> posts =
                await postService.GetLatestPostsAsync();

            feed.Children.Remove(loadingLabel);

            if (posts.Count == 0)
            {
                feed.Children.Add(new Label
                {
                    Text = "No posts yet. Be the first to share something!",
                    TextColor = muted,
                    FontSize = 14,
                    Margin = new Thickness(0, 20),
                    HorizontalTextAlignment = TextAlignment.Center
                });
            }
            else
            {
                foreach (var post in posts)
                {
                    feed.Children.Add(BuildPost(post));
                }
            }
        }
        catch (Exception ex)
        {
            feed.Children.Remove(loadingLabel);

            feed.Children.Add(new Label
            {
                Text = "Could not load community posts.",
                TextColor = Color.FromArgb("#FF7777"),
                FontSize = 15,
                Margin = new Thickness(0, 15)
            });

            var errorLabel = new Label
            {
                Text = ex.Message,
                TextColor = muted,
                FontSize = 12
            };

            feed.Children.Add(errorLabel);

            var retryButton = new Button
            {
                Text = "TRY AGAIN",
                BackgroundColor = gold,
                TextColor = Colors.Black,
                CornerRadius = 9
            };

            retryButton.Clicked += async (s, e) =>
            {
                await LoadPostsAsync();
            };

            feed.Children.Add(retryButton);
        }
        finally
        {
            isLoading = false;
        }
    }

    private View BuildPost(CommunityPostItem post)
    {
        var authorDetails = new VerticalStackLayout
        {
            Spacing = 3,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label
                {
                    Text = string.IsNullOrWhiteSpace(post.Nickname)
                        ? "ZENOVA Member"
                        : post.Nickname,
                    TextColor = Colors.White,
                    FontSize = 15,
                    FontAttributes = FontAttributes.Bold
                },

                new Label
                {
                    Text = post.InstitutionName +
                           " · " + FormatTime(post.CreatedAt),
                    TextColor = muted,
                    FontSize = 11
                }
            }
        };

        View avatar;

        if (!string.IsNullOrWhiteSpace(post.AuthorPhotoURL) &&
            Uri.TryCreate(
                post.AuthorPhotoURL,
                UriKind.Absolute,
                out Uri? photoUri))
        {
            avatar = new Image
            {
                Source = ImageSource.FromUri(photoUri),
                WidthRequest = 44,
                HeightRequest = 44,
                Aspect = Aspect.AspectFill
            };
        }
        else
        {
            avatar = new Label
            {
                Text = string.IsNullOrWhiteSpace(post.Nickname)
                    ? "?"
                    : post.Nickname.Substring(0, 1).ToUpper(),
                FontSize = 20,
                FontAttributes = FontAttributes.Bold,
                TextColor = navy,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                BackgroundColor = gold,
                WidthRequest = 44,
                HeightRequest = 44
            };
        }

        var header = new HorizontalStackLayout
        {
            Spacing = 11,
            Children =
            {
                avatar,
                authorDetails
            }
        };

        var postContent = new VerticalStackLayout
        {
            Spacing = 12
        };

        if (!string.IsNullOrWhiteSpace(post.Text))
        {
            postContent.Children.Add(new Label
            {
                Text = post.Text,
                FontSize = 14,
                TextColor = Colors.White,
                LineHeight = 1.35,
                Margin = new Thickness(0, 10, 0, 5)
            });
        }

        // Display uploaded attachments.
        for (int i = 0; i < post.AttachmentUrls.Count; i++)
        {
            string url = post.AttachmentUrls[i];

            string fileName =
                i < post.AttachmentNames.Count
                    ? post.AttachmentNames[i]
                    : "Attachment";

            string extension =
                System.IO.Path.GetExtension(fileName)
                    .ToLowerInvariant();

            bool isImage = new[]
            {
                ".jpg", ".jpeg", ".png", ".webp"
            }.Contains(extension);

            if (!Uri.TryCreate(
                url,
                UriKind.Absolute,
                out Uri? attachmentUri))
            {
                continue;
            }

            if (isImage)
            {
                var image = new Image
                {
                    Source = ImageSource.FromUri(attachmentUri),
                    Aspect = Aspect.AspectFit,
                    HorizontalOptions = LayoutOptions.Fill,
                    HeightRequest = 260
                };

                postContent.Children.Add(image);
            }
            else
            {
                var documentButton = new Button
                {
                    Text = "📄  " + fileName + "  ·  Open",
                    BackgroundColor = Color.FromArgb("#202B3A"),
                    TextColor = Colors.White,
                    CornerRadius = 9,
                    HorizontalOptions = LayoutOptions.Fill
                };

                string documentUrl = url;

                documentButton.Clicked += async (s, e) =>
                {
                    try
                    {
                        await Launcher.Default.OpenAsync(
                            new Uri(documentUrl));
                    }
                    catch
                    {
                        await DisplayAlert(
                            "Document Error",
                            "This document could not be opened.",
                            "OK");
                    }
                };

                postContent.Children.Add(documentButton);
            }
        }

        // Display an optional website link.
        if (!string.IsNullOrWhiteSpace(post.Link) &&
            Uri.TryCreate(
                post.Link,
                UriKind.Absolute,
                out Uri? websiteUri))
        {
            var linkButton = new Button
            {
                Text = "🔗 Open shared link",
                BackgroundColor = Color.FromArgb("#202B3A"),
                TextColor = gold,
                CornerRadius = 9
            };

            linkButton.Clicked += async (s, e) =>
            {
                try
                {
                    await Launcher.Default.OpenAsync(websiteUri);
                }
                catch
                {
                    await DisplayAlert(
                        "Link Error",
                        "The website link could not be opened.",
                        "OK");
                }
            };

            postContent.Children.Add(linkButton);
        }

        var statistics = new HorizontalStackLayout
        {
            Spacing = 15,
            Children =
            {
                new Label
                {
                    Text = post.LikesCount + " likes",
                    TextColor = muted,
                    FontSize = 12
                },

                new Label
                {
                    Text = post.CommentsCount + " comments",
                    TextColor = muted,
                    FontSize = 12
                }
            }
        };

        var likeButton = new Button
        {
            Text = "♡ Like",
            BackgroundColor = Colors.Transparent,
            TextColor = gold,
            FontSize = 13,
            Padding = new Thickness(5)
        };

        likeButton.Clicked += async (s, e) =>
        {
            await DisplayAlert(
                "Likes",
                "The database-backed like system has not been connected yet.",
                "OK");
        };

        var commentButton = new Button
        {
            Text = "Comment",
            BackgroundColor = Colors.Transparent,
            TextColor = Colors.White,
            FontSize = 13,
            Padding = new Thickness(5)
        };

        commentButton.Clicked += async (s, e) =>
        {
            await DisplayAlert(
                "Comments",
                "The database-backed comment system has not been connected yet.",
                "OK");
        };

        var actions = new HorizontalStackLayout
        {
            Spacing = 20,
            Children =
            {
                likeButton,
                commentButton
            }
        };

        var postLayout = new VerticalStackLayout
        {
            Spacing = 10,
            Padding = new Thickness(0, 15, 0, 15),
            Children =
            {
                header,
                postContent,
                statistics,
                actions
            }
        };

        var separator = new BoxView
        {
            HeightRequest = 1,
            Color = Color.FromArgb("#263343"),
            Margin = new Thickness(0, 5)
        };

        return new VerticalStackLayout
        {
            Spacing = 0,
            Children =
            {
                postLayout,
                separator
            }
        };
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
}
