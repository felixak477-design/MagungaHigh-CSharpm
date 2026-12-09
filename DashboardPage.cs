
using Microsoft.Maui.Controls;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.ApplicationModel.Communication;
using Microsoft.Maui.Storage;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

#if ANDROID
using Android.Content;
using Android.Provider;
#endif

namespace MagungaHigh;

public class DashboardPage : ContentPage
{
    private readonly Color navy = Color.FromArgb("#10182B");
    private readonly Color gold = Color.FromArgb("#D4AF37");
    private readonly Color cardColor = Color.FromArgb("#1C263A");
    private readonly Color muted = Color.FromArgb("#AAB3C2");

    private readonly CommunityPostService postService = new();

    private readonly VerticalStackLayout postsContainer;
    private readonly Button plusButton;
    private readonly VerticalStackLayout plusMenu;

    private readonly Frame toastFrame;
    private readonly Label toastLabel;

    private ScrollView? homeScrollView;
    private double savedScrollY;
    private bool preserveFeedPosition;

    private bool isLoading;
    private bool animatePlus;

    private CancellationTokenSource? toastCancellation;

    private const string SuperAdminEmail =
        "felixak477@gmail.com";

    public DashboardPage()
    {
        Title = "ZENOVA";
        BackgroundColor = navy;

        postsContainer = new VerticalStackLayout
        {
            Spacing = 14
        };

        plusButton = new Button
        {
            Text = "+",
            FontSize = 30,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.White,
            Background = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops =
                {
                    new GradientStop(Color.FromArgb("#8B5CF6"), 0.0f),
                    new GradientStop(Color.FromArgb("#EC4899"), 0.5f),
                    new GradientStop(Color.FromArgb("#D4AF37"), 1.0f)
                }
            },
            CornerRadius = 28,
            WidthRequest = 52,
            HeightRequest = 52,
            Padding = 0,
            Shadow = new Shadow
            {
                Brush = new SolidColorBrush(Color.FromArgb("#C084FC")),
                Offset = new Point(0, 0),
                Radius = 15,
                Opacity = 0.85f
            }
        };

        plusMenu = BuildPlusMenu();
        plusMenu.IsVisible = false;

        plusButton.Clicked += async (s, e) =>
        {
            plusMenu.IsVisible = !plusMenu.IsVisible;

            if (plusMenu.IsVisible)
                await plusMenu.FadeTo(1, 180);
        };

        toastLabel = new Label
        {
            Text = "",
            TextColor = Colors.White,
            FontSize = 13,
            FontAttributes = FontAttributes.Bold,
            HorizontalTextAlignment = TextAlignment.Center
        };

        toastFrame = new Frame
        {
            BackgroundColor = Color.FromArgb("#26354D"),
            BorderColor = gold,
            CornerRadius = 20,
            Padding = new Thickness(18, 11),
            HasShadow = true,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Start,
            Margin = new Thickness(15, 135, 15, 0),
            Opacity = 0,
            IsVisible = false,
            InputTransparent = true,
            Content = toastLabel
        };

        var mainLayout = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star)
            }
        };

        var header = BuildHeader();
        var navigation = BuildTopNavigation();
        var content = BuildHomeContent();

        mainLayout.Add(header);
        Grid.SetRow(header, 0);

        mainLayout.Add(navigation);
        Grid.SetRow(navigation, 1);

        mainLayout.Add(content);
        Grid.SetRow(content, 2);

        var root = new Grid();

        root.Children.Add(mainLayout);
        root.Children.Add(toastFrame);

        Content = root;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        animatePlus = true;
        _ = AnimatePlusButtonAsync();

        if (preserveFeedPosition)
        {
            preserveFeedPosition = false;

            if (homeScrollView != null)
            {
                await Task.Delay(120);

                await homeScrollView.ScrollToAsync(
                    0,
                    savedScrollY,
                    false);
            }
        }
        else
        {
            await LoadHomePostsAsync();
        }
    }

    protected override void OnDisappearing()
    {
        animatePlus = false;
        toastCancellation?.Cancel();

        base.OnDisappearing();
    }

    // TEMPORARY TOAST MESSAGE
    private async Task ShowToastAsync(string message)
    {
        toastCancellation?.Cancel();
        toastCancellation?.Dispose();

        toastCancellation = new CancellationTokenSource();
        CancellationToken token = toastCancellation.Token;

        toastLabel.Text = message;
        toastFrame.IsVisible = true;
        toastFrame.Opacity = 0;

        await toastFrame.FadeTo(1, 180);

        try
        {
            await Task.Delay(1700, token);

            await toastFrame.FadeTo(0, 250);
            toastFrame.IsVisible = false;
        }
        catch (TaskCanceledException)
        {
            toastFrame.Opacity = 0;
            toastFrame.IsVisible = false;
        }
    }

    private View BuildHeader()
    {
        var header = new Grid
        {
            Padding = new Thickness(13, 9),
            BackgroundColor = Color.FromArgb("#172239"),
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };

        var brand = new HorizontalStackLayout
        {
            Spacing = 12,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label
                {
                    Text = "ZENOVA",
                    FontSize = 23,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = gold,
                    VerticalTextAlignment = TextAlignment.Center
                },
                plusButton
            }
        };

        var profileButton = new Button
        {
            Text = "●",
            FontSize = 25,
            BackgroundColor = cardColor,
            TextColor = gold,
            CornerRadius = 28,
            WidthRequest = 48,
            HeightRequest = 48,
            Padding = 0
        };

        profileButton.Clicked += async (s, e) =>
        {
            await Navigation.PushAsync(new ProfilePage());
        };

        header.Add(brand);
        header.Add(profileButton);
        Grid.SetColumn(profileButton, 1);

        return new VerticalStackLayout
        {
            Spacing = 0,
            Children =
            {
                header,
                plusMenu
            }
        };
    }

    private async Task AnimatePlusButtonAsync()
    {
        while (animatePlus)
        {
            try
            {
                await plusButton.ScaleTo(1.12, 650);
                await plusButton.ScaleTo(1.0, 650);
            }
            catch
            {
                break;
            }
        }
    }

    private VerticalStackLayout BuildPlusMenu()
    {
        var menu = new VerticalStackLayout
        {
            BackgroundColor = Color.FromArgb("#1C263A"),
            Padding = new Thickness(14),
            Spacing = 7,
            Margin = new Thickness(12, 3, 12, 10)
        };

        menu.Children.Add(new Label
        {
            Text = "CREATE SOMETHING",
            FontSize = 12,
            FontAttributes = FontAttributes.Bold,
            TextColor = gold,
            Margin = new Thickness(4, 0, 0, 5)
        });

        AddMenuOption(menu, "＋  Add Post", async () =>
        {
            await Navigation.PushAsync(new CommunityPostPage());
        });

        AddMenuOption(menu, "▶  Reels", async () =>
        {
            await DisplayAlert("Reels", "The Reels screen will be added next.", "OK");
        });

        AddMenuOption(menu, "▤  Documents", async () =>
        {
            await DisplayAlert("Documents", "The Documents screen will be added next.", "OK");
        });

        AddMenuOption(menu, "☷  Forum", async () =>
        {
            await DisplayAlert("Forum", "The Forum screen will be added next.", "OK");
        });

        AddMenuOption(menu, "✎  Note", async () =>
        {
            await DisplayAlert("Notes", "The Notes screen with selectable backgrounds will be added next.", "OK");
        });

        return menu;
    }

    private void AddMenuOption(
        VerticalStackLayout menu,
        string text,
        Func<Task> action)
    {
        var button = new Button
        {
            Text = text,
            FontSize = 15,
            HorizontalOptions = LayoutOptions.Center,
            BackgroundColor = cardColor,
            TextColor = Colors.White,
            CornerRadius = 9,
            HeightRequest = 45,
            Padding = new Thickness(12, 0)
        };

        button.Clicked += async (s, e) =>
        {
            plusMenu.IsVisible = false;
            await action();
        };

        menu.Children.Add(button);
    }

    private View BuildTopNavigation()
    {
        var navigation = new Grid
        {
            BackgroundColor = Color.FromArgb("#172239"),
            Padding = new Thickness(3, 5),
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            }
        };

        string[] names =
        {
            "Home", "Discover", "Messages", "Alerts", "Profile"
        };

        string[] icons =
        {
            "⌂", "◎", "✉", "♢", "●"
        };

        for (int i = 0; i < names.Length; i++)
        {
            string section = names[i];

            var icon = new Label
            {
                Text = icons[i],
                FontSize = 26,
                FontAttributes = FontAttributes.Bold,
                TextColor = gold,
                HorizontalTextAlignment = TextAlignment.Center
            };

            var name = new Label
            {
                Text = section,
                FontSize = 10,
                TextColor = Colors.White,
                HorizontalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.TailTruncation
            };

            var item = new VerticalStackLayout
            {
                Spacing = 1,
                Padding = new Thickness(0, 3),
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill,
                Children = { icon, name }
            };

            var tap = new TapGestureRecognizer();

            tap.Tapped += async (s, e) =>
            {
                await OpenSection(section);
            };

            item.GestureRecognizers.Add(tap);

            navigation.Add(item);
            Grid.SetColumn(item, i);
        }

        return navigation;
    }

    private async Task OpenSection(string section)
    {
        switch (section)
        {
            case "Home":
                await LoadHomePostsAsync();
                break;

            case "Discover":
                await Navigation.PushAsync(new CommunityPage());
                break;

            case "Messages":
                await Navigation.PushAsync(new MessagesPage());
                break;

            case "Alerts":
                await Navigation.PushAsync(new NotificationsPage());
                break;

            case "Profile":
                await Navigation.PushAsync(new ProfilePage());
                break;
        }
    }

    private View BuildHomeContent()
    {
        var feed = new VerticalStackLayout
        {
            Spacing = 13,
            Padding = new Thickness(12, 12, 12, 25)
        };

        feed.Children.Add(new Label
        {
            Text = "Home",
            FontSize = 25,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.White
        });

        feed.Children.Add(new Label
        {
            Text = "Connect. Learn. Grow.",
            FontSize = 13,
            TextColor = muted
        });

        feed.Children.Add(BuildLearningCentre());

        feed.Children.Add(new Label
        {
            Text = "LATEST POSTS",
            FontSize = 16,
            FontAttributes = FontAttributes.Bold,
            TextColor = gold,
            Margin = new Thickness(0, 8, 0, 0)
        });

        feed.Children.Add(postsContainer);

        homeScrollView = new ScrollView
        {
            Content = feed
        };

        return homeScrollView;
    }

    private View BuildLearningCentre()
    {
        var button = new Button
        {
            Text = "OPEN LEARNING CENTRE →",
            BackgroundColor = gold,
            TextColor = Colors.Black,
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 9,
            HeightRequest = 45
        };

        button.Clicked += async (s, e) =>
        {
            await DisplayAlert(
                "Learning Centre",
                "Learning Centre will be connected next.",
                "OK");
        };

        return new Frame
        {
            BackgroundColor = cardColor,
            BorderColor = gold,
            CornerRadius = 12,
            Padding = 14,
            HasShadow = false,
            Content = new VerticalStackLayout
            {
                Spacing = 9,
                Children =
                {
                    new Label
                    {
                        Text = "📚 Learning Centre",
                        FontSize = 18,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = gold
                    },
                    new Label
                    {
                        Text = "Access learning materials, notes and revision resources.",
                        FontSize = 13,
                        TextColor = Colors.White
                    },
                    button
                }
            }
        };
    }

    private async Task LoadHomePostsAsync()
    {
        if (isLoading)
            return;

        isLoading = true;
        postsContainer.Children.Clear();

        postsContainer.Children.Add(new ActivityIndicator
        {
            IsRunning = true,
            Color = gold,
            HorizontalOptions = LayoutOptions.Center
        });

        postsContainer.Children.Add(new Label
        {
            Text = "Loading posts...",
            TextColor = muted,
            HorizontalTextAlignment = TextAlignment.Center
        });

        try
        {
            List<CommunityPostItem> posts =
                await postService.GetLatestPostsAsync();

            postsContainer.Children.Clear();

            if (posts.Count == 0)
            {
                postsContainer.Children.Add(new Label
                {
                    Text = "No posts yet. Be the first to share something!",
                    TextColor = muted,
                    FontSize = 14,
                    HorizontalTextAlignment = TextAlignment.Center,
                    Margin = new Thickness(0, 25)
                });

                return;
            }

            foreach (CommunityPostItem post in posts)
            {
                postsContainer.Children.Add(BuildPost(post));
            }
        }
        catch (Exception ex)
        {
            postsContainer.Children.Clear();

            postsContainer.Children.Add(new Label
            {
                Text = "Could not load posts.",
                TextColor = Color.FromArgb("#FF7777"),
                FontSize = 15
            });

            postsContainer.Children.Add(new Label
            {
                Text = ex.Message,
                TextColor = muted,
                FontSize = 12
            });

            var retryButton = new Button
            {
                Text = "TRY AGAIN",
                BackgroundColor = gold,
                TextColor = Colors.Black
            };

            retryButton.Clicked += async (s, e) =>
            {
                await LoadHomePostsAsync();
            };

            postsContainer.Children.Add(retryButton);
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
                    Text = post.InstitutionName + " · " + FormatTime(post.CreatedAt),
                    TextColor = muted,
                    FontSize = 11
                }
            }
        };

        View avatar;

        if (!string.IsNullOrWhiteSpace(post.AuthorPhotoURL) &&
            Uri.TryCreate(post.AuthorPhotoURL, UriKind.Absolute, out Uri? photoUri))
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
                FontSize = 19,
                FontAttributes = FontAttributes.Bold,
                TextColor = navy,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                BackgroundColor = gold,
                WidthRequest = 44,
                HeightRequest = 44
            };
        }

        var postHeader = new HorizontalStackLayout
        {
            Spacing = 10,
            Children = { avatar, authorDetails }
        };

        var postContent = new VerticalStackLayout
        {
            Spacing = 10
        };

        if (!string.IsNullOrWhiteSpace(post.Text))
        {
            postContent.Children.Add(new Label
            {
                Text = post.Text,
                FontSize = 14,
                TextColor = Colors.White,
                LineBreakMode = LineBreakMode.WordWrap,
                Margin = new Thickness(0, 4)
            });
        }

        for (int i = 0; i < post.AttachmentUrls.Count; i++)
        {
            string url = post.AttachmentUrls[i];

            string fileName = i < post.AttachmentNames.Count
                ? post.AttachmentNames[i]
                : "Attachment";

            string extension = Path.GetExtension(fileName).ToLowerInvariant();

            bool isImage = new[]
            {
                ".jpg", ".jpeg", ".png", ".webp"
            }.Contains(extension);

            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? attachmentUri))
                continue;

            if (isImage)
            {
                Uri imageUri = attachmentUri;

                var image = new Image
                {
                    Source = ImageSource.FromUri(imageUri),
                    Aspect = Aspect.AspectFill,
                    HorizontalOptions = LayoutOptions.FillAndExpand,
                    HeightRequest = 320
                };

                var tap = new TapGestureRecognizer();

                tap.Tapped += async (s, e) =>
                {
                    if (homeScrollView != null)
                        savedScrollY = homeScrollView.ScrollY;

                    preserveFeedPosition = true;

                    await Navigation.PushModalAsync(
                        new PhotoViewerPage(imageUri));
                };

                image.GestureRecognizers.Add(tap);
                postContent.Children.Add(image);
            }
            else
            {
                Uri documentUri = attachmentUri;

                var documentButton = new Button
                {
                    Text = "📄  " + fileName + "  ·  Open",
                    BackgroundColor = Color.FromArgb("#26354D"),
                    TextColor = Colors.White,
                    CornerRadius = 9
                };

                documentButton.Clicked += async (s, e) =>
                {
                    try
                    {
                        await Launcher.Default.OpenAsync(documentUri);
                    }
                    catch
                    {
                        await DisplayAlert("Document", "Could not open this document.", "OK");
                    }
                };

                postContent.Children.Add(documentButton);
            }
        }

        if (!string.IsNullOrWhiteSpace(post.Link) &&
            Uri.TryCreate(post.Link, UriKind.Absolute, out Uri? websiteUri))
        {
            Uri linkUri = websiteUri;

            var linkButton = new Button
            {
                Text = "🔗 Open shared link",
                BackgroundColor = Color.FromArgb("#26354D"),
                TextColor = gold,
                CornerRadius = 9
            };

            linkButton.Clicked += async (s, e) =>
            {
                try
                {
                    await Launcher.Default.OpenAsync(linkUri);
                }
                catch
                {
                    await DisplayAlert("Link", "Could not open this link.", "OK");
                }
            };

            postContent.Children.Add(linkButton);
        }

        var likesLabel = new Label
        {
            Text = "Loading likes...",
            TextColor = muted,
            FontSize = 12
        };

        var commentsLabel = new Label
        {
            Text = "Loading comments...",
            TextColor = muted,
            FontSize = 12
        };

        var statistics = new HorizontalStackLayout
        {
            Spacing = 15,
            Children = { likesLabel, commentsLabel }
        };

        var likeButton = new Button
        {
            Text = "♡ Like",
            TextColor = gold,
            BackgroundColor = Colors.Transparent,
            FontSize = 13,
            Padding = new Thickness(5, 4),
            CornerRadius = 8
        };

        var commentButton = new Button
        {
            Text = "Comment",
            TextColor = Colors.White,
            BackgroundColor = Colors.Transparent,
            FontSize = 13,
            Padding = new Thickness(5, 4),
            CornerRadius = 8
        };

        var shareLabel = new Label
        {
            Text = "Share",
            TextColor = Colors.White,
            FontSize = 13,
            VerticalTextAlignment = TextAlignment.Center
        };

        // INLINE COMMENTS PANEL
        var commentsPanel = new CommunityCommentsPanel(
            post,
            async () =>
            {
                await RefreshPostActivityAsync(
                    post.PostId,
                    likesLabel,
                    commentsLabel,
                    likeButton);
            });

        commentsPanel.IsVisible = false;

        likeButton.Clicked += async (s, e) =>
        {
            if (!likeButton.IsEnabled)
                return;

            likeButton.IsEnabled = false;

            try
            {
                bool liked = await postService.ToggleLikeAsync(post.PostId);

                await RefreshPostActivityAsync(
                    post.PostId,
                    likesLabel,
                    commentsLabel,
                    likeButton);

                await ShowToastAsync(
                    liked
                        ? "You liked this post"
                        : "Like removed");
            }
            catch (Exception ex)
            {
                await DisplayAlert(
                    "Like",
                    "Could not update your like.\n" + ex.Message,
                    "OK");
            }
            finally
            {
                likeButton.IsEnabled = true;
            }
        };

        commentButton.Clicked += async (s, e) =>
        {
            commentButton.IsEnabled = false;

            try
            {
                bool opening = !commentsPanel.IsVisible;

                if (opening)
                {
                    commentsPanel.IsVisible = true;
                    commentsPanel.Opacity = 0;

                    await commentsPanel.InitializeAsync();
                    await commentsPanel.FadeTo(1, 180);

                    commentButton.Text = "Hide comments";
                }
                else
                {
                    await commentsPanel.FadeTo(0, 120);
                    commentsPanel.IsVisible = false;
                    commentButton.Text = "Comment";
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert(
                    "Comments",
                    "Could not open comments.\n" + ex.Message,
                    "OK");
            }
            finally
            {
                commentButton.IsEnabled = true;
            }
        };

        var actions = new HorizontalStackLayout
        {
            Spacing = 12,
            Children =
            {
                likeButton,
                commentButton,
                shareLabel
            }
        };

        var postCard = new VerticalStackLayout
        {
            Spacing = 11,
            Padding = new Thickness(12),
            Children =
            {
                postHeader,
                postContent,
                statistics,
                new BoxView
                {
                    HeightRequest = 1,
                    Color = Color.FromArgb("#344158")
                },
                actions,
                commentsPanel
            }
        };

        var card = new Frame
        {
            BackgroundColor = cardColor,
            BorderColor = Colors.Transparent,
            CornerRadius = 0,
            Padding = 0,
            HasShadow = false,
            Margin = new Thickness(0, 4),
            Content = postCard
        };

        _ = RefreshPostActivityAsync(
            post.PostId,
            likesLabel,
            commentsLabel,
            likeButton);

        return card;
    }

    private async Task RefreshPostActivityAsync(
        string postId,
        Label likesLabel,
        Label commentsLabel,
        Button likeButton)
    {
        try
        {
            var activity =
                await postService.GetPostActivityAsync(postId);

            MainThread.BeginInvokeOnMainThread(() =>
            {
                likesLabel.Text = activity.Likes + " likes";
                commentsLabel.Text = activity.Comments + " comments";

                likeButton.Text = activity.IsLiked
                    ? "♥ Liked"
                    : "♡ Like";

                likeButton.TextColor = activity.IsLiked
                    ? Color.FromArgb("#FF6B8A")
                    : gold;
            });
        }
        catch (Exception ex)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                likesLabel.Text = "Likes could not load";
                commentsLabel.Text = "Comments could not load";
            });

            System.Diagnostics.Debug.WriteLine(
                "Post activity error: " + ex);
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

    // FULL IMAGE VIEWER
    private class PhotoViewerPage : ContentPage
    {
        private static readonly HttpClient http = new();

        private readonly Uri imageUri;

        private readonly Button downloadButton;
        private readonly Button reportButton;

        private bool isDownloading;
        private bool isReporting;

        public PhotoViewerPage(Uri imageUri)
        {
            this.imageUri = imageUri;

            BackgroundColor = Colors.Black;
            NavigationPage.SetHasNavigationBar(this, false);

            downloadButton = new Button
            {
                Text = "↓ Download",
                BackgroundColor = Color.FromArgb("#26354D"),
                TextColor = Colors.White,
                CornerRadius = 9,
                HorizontalOptions = LayoutOptions.Fill
            };

            reportButton = new Button
            {
                Text = "⚑ Report",
                BackgroundColor = Color.FromArgb("#542D39"),
                TextColor = Colors.White,
                CornerRadius = 9,
                HorizontalOptions = LayoutOptions.Fill
            };

            var closeButton = new Button
            {
                Text = "✕ Close",
                BackgroundColor = Color.FromArgb("#26354D"),
                TextColor = Colors.White,
                CornerRadius = 9,
                HorizontalOptions = LayoutOptions.Fill
            };

            downloadButton.Clicked += async (s, e) =>
                await DownloadImageAsync();

            reportButton.Clicked += async (s, e) =>
                await ReportImageAsync();

            closeButton.Clicked += async (s, e) =>
                await Navigation.PopModalAsync();

            var image = new Image
            {
                Source = ImageSource.FromUri(imageUri),
                Aspect = Aspect.AspectFit,
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill
            };

            var buttons = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Star)
                },
                ColumnSpacing = 7,
                Children =
                {
                    downloadButton,
                    reportButton,
                    closeButton
                }
            };

            Grid.SetColumn(downloadButton, 0);
            Grid.SetColumn(reportButton, 1);
            Grid.SetColumn(closeButton, 2);

            Content = new Grid
            {
                Padding = 12,
                RowDefinitions =
                {
                    new RowDefinition(GridLength.Auto),
                    new RowDefinition(GridLength.Star)
                },
                Children =
                {
                    buttons,
                    image
                }
            };

            Grid.SetRow(buttons, 0);
            Grid.SetRow(image, 1);
        }

        // DOWNLOAD TO ANDROID GALLERY
        private async Task DownloadImageAsync()
        {
            if (isDownloading)
                return;

            isDownloading = true;
            downloadButton.IsEnabled = false;
            downloadButton.Text = "Downloading...";

            try
            {
                using HttpResponseMessage response =
                    await http.GetAsync(imageUri);

                response.EnsureSuccessStatusCode();

                byte[] bytes =
                    await response.Content.ReadAsByteArrayAsync();

                if (bytes.Length == 0)
                    throw new Exception("The image is empty.");

                string mimeType =
                    response.Content.Headers.ContentType?.MediaType
                    ?? "image/jpeg";

                string extension = mimeType switch
                {
                    "image/png" => ".png",
                    "image/webp" => ".webp",
                    "image/gif" => ".gif",
                    _ => ".jpg"
                };

                string fileName =
                    "MagungaHigh_" +
                    DateTime.Now.ToString("yyyyMMdd_HHmmss") +
                    extension;

#if ANDROID
                await SaveToAndroidGalleryAsync(
                    bytes,
                    fileName,
                    mimeType);
#else
                string path = Path.Combine(
                    FileSystem.CacheDirectory,
                    fileName);

                await File.WriteAllBytesAsync(path, bytes);

                await Share.Default.RequestAsync(
                    new ShareFileRequest
                    {
                        Title = "Save image",
                        File = new ShareFile(path)
                    });
#endif

                await DisplayAlert(
                    "Download complete",
                    "The image has been saved to Pictures/MagungaHigh.",
                    "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert(
                    "Download failed",
                    ex.Message,
                    "OK");
            }
            finally
            {
                isDownloading = false;
                downloadButton.IsEnabled = true;
                downloadButton.Text = "↓ Download";
            }
        }

#if ANDROID
        private static async Task SaveToAndroidGalleryAsync(
            byte[] bytes,
            string fileName,
            string mimeType)
        {
            var context = Android.App.Application.Context;
            var resolver = context.ContentResolver;

            var values = new ContentValues();
            values.Put("display_name", fileName);
            values.Put("mime_type", mimeType);

            if (Android.OS.Build.VERSION.SdkInt >=
                Android.OS.BuildVersionCodes.Q)
            {
                values.Put(
                    "relative_path",
                    "Pictures/MagungaHigh");
            }

            Android.Net.Uri? imageCollection =
                MediaStore.Images.Media.ExternalContentUri;

            Android.Net.Uri? imageUri =
                resolver.Insert(imageCollection, values);

            if (imageUri == null)
                throw new Exception("Android could not create the gallery file.");

            try
            {
                using Stream? output =
                    resolver.OpenOutputStream(imageUri);

                if (output == null)
                    throw new Exception("Could not open the gallery file.");

                await output.WriteAsync(bytes, 0, bytes.Length);
                await output.FlushAsync();
            }
            catch
            {
                resolver.Delete(imageUri, null, null);
                throw;
            }
        }
#endif

        // REPORT IMAGE BY EMAIL
        private async Task ReportImageAsync()
        {
            if (isReporting)
                return;

            isReporting = true;
            reportButton.IsEnabled = false;
            reportButton.Text = "Preparing...";

            string? attachmentPath = null;

            try
            {
                using HttpResponseMessage response =
                    await http.GetAsync(imageUri);

                response.EnsureSuccessStatusCode();

                byte[] bytes =
                    await response.Content.ReadAsByteArrayAsync();

                if (bytes.Length == 0)
                    throw new Exception("The image could not be downloaded.");

                string mimeType =
                    response.Content.Headers.ContentType?.MediaType
                    ?? "image/jpeg";

                string extension = mimeType switch
                {
                    "image/png" => ".png",
                    "image/webp" => ".webp",
                    "image/gif" => ".gif",
                    _ => ".jpg"
                };

                attachmentPath = Path.Combine(
                    FileSystem.CacheDirectory,
                    "MagungaHigh_Report_" +
                    DateTime.Now.ToString("yyyyMMdd_HHmmss") +
                    extension);

                await File.WriteAllBytesAsync(
                    attachmentPath,
                    bytes);

                var message = new EmailMessage
                {
                    Subject = "Magunga High image report",
                    Body =
                        "Hello Superadmin,\n\n" +
                        "I would like to report this image from the Magunga High community feed.\n\n" +
                        "Image URL:\n" + imageUri.AbsoluteUri +
                        "\n\nPlease review this image.\n\n" +
                        "Sent from the Magunga High app.",
                    To = new List<string>
                    {
                        "felixak477@gmail.com"
                    }
                };

                message.Attachments.Add(
                    new EmailAttachment(attachmentPath));

                await Email.Default.ComposeAsync(message);
            }
            catch (FeatureNotSupportedException)
            {
                await DisplayAlert(
                    "Email unavailable",
                    "This phone does not have a compatible email app configured.",
                    "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert(
                    "Report",
                    "Could not prepare the report.\n" + ex.Message,
                    "OK");
            }
            finally
            {
                isReporting = false;
                reportButton.IsEnabled = true;
                reportButton.Text = "⚑ Report";
            }
        }
    }
}
