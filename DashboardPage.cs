using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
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
using Android.Media;
using Android.Provider;
#endif

namespace MagungaHigh;

public class DashboardPage : ContentPage
{
    private readonly Color navy = Color.FromArgb("#10182B");
    private readonly Color gold = Color.FromArgb("#D4AF37");
    private readonly Color cardColor = Color.FromArgb("#1C263A");
    private readonly Color mutedGold = Color.FromArgb("#C6A94A");

    private const string HeadingFont = "Serif";
    private const string BodyFont = "SansSerif";

    private readonly CommunityPostService postService = new();
    private readonly FirebaseSessionService sessionService = new();

    private readonly VerticalStackLayout postsContainer;
    private readonly HorizontalStackLayout storiesRow;
    private readonly Button plusButton;
    private readonly VerticalStackLayout plusMenu;

    private readonly Frame toastFrame;
    private readonly Label toastLabel;

    private readonly Border jumpToNewPostsPill;

    private ScrollView? homeScrollView;
    private double savedScrollY;
    private bool preserveFeedPosition;
    private bool hasNewPostsWhileScrolled;

    private bool isLoading;
    private bool isTogglingMenu;

    private CancellationTokenSource? pageCancellation;
    private CancellationTokenSource? toastCancellation;

    private const string SuperAdminEmail = "felixak477@gmail.com";

    public DashboardPage()
    {
        Title = "ZENOVA";
        BackgroundColor = navy;

        NavigationPage.SetHasNavigationBar(this, false);

        postsContainer = new VerticalStackLayout
        {
            Spacing = 22
        };

        storiesRow = new HorizontalStackLayout
        {
            Spacing = 17,
            Padding = new Thickness(15, 4, 15, 8)
        };

        plusButton = new Button
        {
            Text = "+",
            FontSize = 30,
            FontFamily = HeadingFont,
            FontAttributes = FontAttributes.Bold,
            TextColor = navy,
            BackgroundColor = gold,
            CornerRadius = 28,
            WidthRequest = 49,
            HeightRequest = 49,
            Padding = 0,
            Shadow = new Shadow
            {
                Brush = new SolidColorBrush(gold),
                Offset = new Point(0, 0),
                Radius = 12,
                Opacity = 0.45f
            }
        };

        plusMenu = BuildPlusMenu();
        plusMenu.IsVisible = false;
        plusMenu.Opacity = 0;

        plusButton.Clicked += async (s, e) =>
        {
            if (isTogglingMenu)
                return;

            isTogglingMenu = true;
            try
            {
                if (!plusMenu.IsVisible)
                {
                    plusMenu.Opacity = 0;
                    plusMenu.IsVisible = true;
                    await plusMenu.FadeTo(1, 180);
                }
                else
                {
                    await plusMenu.FadeTo(0, 120);
                    plusMenu.IsVisible = false;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Menu toggle error: " + ex);
            }
            finally
            {
                isTogglingMenu = false;
            }
        };

        toastLabel = new Label
        {
            Text = "",
            TextColor = gold,
            FontSize = 13,
            FontFamily = BodyFont,
            FontAttributes = FontAttributes.Bold,
            HorizontalTextAlignment = TextAlignment.Center
        };

        toastFrame = new Frame
        {
            BackgroundColor = cardColor,
            BorderColor = Colors.Transparent,
            CornerRadius = 18,
            Padding = new Thickness(18, 11),
            HasShadow = false,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Start,
            Margin = new Thickness(15, 115, 15, 0),
            Opacity = 0,
            IsVisible = false,
            InputTransparent = true,
            Content = toastLabel
        };

        var jumpButton = new Button
        {
            Text = "↑ New posts",
            BackgroundColor = gold,
            TextColor = navy,
            FontSize = 12,
            FontFamily = BodyFont,
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 16,
            Padding = new Thickness(14, 6),
            HeightRequest = 34
        };

        jumpButton.Clicked += async (s, e) =>
        {
            hasNewPostsWhileScrolled = false;
            jumpToNewPostsPill.IsVisible = false;
            jumpToNewPostsPill.Opacity = 0;

            if (homeScrollView != null)
                await homeScrollView.ScrollToAsync(0, 0, true);
        };

        jumpToNewPostsPill = new Border
        {
            BackgroundColor = gold,
            Stroke = Colors.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Padding = 0,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Start,
            Margin = new Thickness(0, 120, 0, 0),
            IsVisible = false,
            Opacity = 0,
            Content = jumpButton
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
        root.Children.Add(jumpToNewPostsPill);
        root.Children.Add(toastFrame);

        Content = root;
        RebuildStories();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        pageCancellation?.Cancel();
        pageCancellation?.Dispose();
        pageCancellation = new CancellationTokenSource();

        _ = AnimatePlusButtonAsync(pageCancellation.Token);

        if (preserveFeedPosition)
        {
            preserveFeedPosition = false;

            if (homeScrollView != null)
            {
                try
                {
                    await Task.Delay(120, pageCancellation.Token);
                    await homeScrollView.ScrollToAsync(0, savedScrollY, false);
                }
                catch (TaskCanceledException)
                {
                    // Page disappeared before scroll restoration completed.
                }
            }
        }
        else if (postsContainer.Children.Count == 0)
        {
            await LoadHomePostsAsync(forceRefresh: false);
        }
    }

    protected override void OnDisappearing()
    {
        pageCancellation?.Cancel();
        pageCancellation?.Dispose();
        pageCancellation = null;

        toastCancellation?.Cancel();
        toastCancellation?.Dispose();
        toastCancellation = null;

        base.OnDisappearing();
    }

    private async Task ShowToastAsync(string message)
    {
        toastCancellation?.Cancel();
        toastCancellation?.Dispose();

        toastCancellation = new CancellationTokenSource();
        CancellationToken token = toastCancellation.Token;

        toastLabel.Text = message;
        toastFrame.IsVisible = true;
        toastFrame.Opacity = 0;

        try
        {
            await toastFrame.FadeTo(1, 180);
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

    // SOFT BUBBLE SOUND ON LIKE
    private static void PlayBubbleSound()
    {
        _ = Task.Run(() =>
        {
            try
            {
#if ANDROID
                const int sampleRate = 22050;
                const double durationSec = 0.065;
                int sampleCount = (int)(sampleRate * durationSec);
                short[] samples = new short[sampleCount];

                double phase = 0;
                for (int i = 0; i < sampleCount; i++)
                {
                    double progress = (double)i / sampleCount;
                    double freq = 340.0 + (460.0 * progress * progress);
                    double envelope = Math.Sin(progress * Math.PI);
                    phase += (2.0 * Math.PI * freq) / sampleRate;
                    double sample = Math.Sin(phase) * envelope * 0.14;
                    samples[i] = (short)(sample * short.MaxValue);
                }

                int bufferSize = sampleCount * sizeof(short);
                var track = new AudioTrack(
                    Android.Media.Stream.Music,
                    sampleRate,
                    ChannelOut.Mono,
                    Android.Media.Encoding.Pcm16bit,
                    bufferSize,
                    AudioTrackMode.Static);

                track.Write(samples, 0, sampleCount);
                track.Play();
                Thread.Sleep(85);
                track.Stop();
                track.Release();
#endif
            }
            catch
            {
                // Ignore audio hardware errors silently.
            }
        });
    }

    // ZENOVA HEADER
    private View BuildHeader()
    {
        var header = new Grid
        {
            Padding = new Thickness(15, 10),
            BackgroundColor = navy,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };

        var brand = new HorizontalStackLayout
        {
            Spacing = 13,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label
                {
                    Text = "ZENOVA",
                    FontSize = 30,
                    FontFamily = HeadingFont,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = gold,
                    VerticalTextAlignment = TextAlignment.Center,
                    CharacterSpacing = 2.5
                },
                plusButton
            }
        };

        var profileButton = new Button
        {
            Text = "◉",
            FontSize = 22,
            BackgroundColor = cardColor,
            TextColor = gold,
            CornerRadius = 25,
            WidthRequest = 47,
            HeightRequest = 47,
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

    private async Task AnimatePlusButtonAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                await plusButton.ScaleTo(1.09, 700);
                if (token.IsCancellationRequested)
                    break;

                await plusButton.ScaleTo(1.0, 700);
            }
            catch (TaskCanceledException)
            {
                break;
            }
            catch
            {
                break;
            }
        }

        try
        {
            plusButton.Scale = 1.0;
        }
        catch
        {
            // Ignore if view is already torn down.
        }
    }

    // CREATE MENU
    private VerticalStackLayout BuildPlusMenu()
    {
        var menu = new VerticalStackLayout
        {
            BackgroundColor = cardColor,
            Padding = new Thickness(14),
            Spacing = 7,
            Margin = new Thickness(12, 3, 12, 10)
        };

        menu.Children.Add(new Label
        {
            Text = "CREATE",
            FontSize = 18,
            FontFamily = HeadingFont,
            FontAttributes = FontAttributes.Bold,
            TextColor = gold,
            CharacterSpacing = 1,
            Margin = new Thickness(4, 0, 0, 5)
        });

        AddMenuOption(menu, "＋  Add Post", async () =>
        {
            await Navigation.PushAsync(new CommunityPostPage());
        });

        AddMenuOption(menu, "◉  Add Story", async () =>
        {
            await PromptAddStoryAsync();
        });

        AddMenuOption(menu, "▶  Reels", async () =>
        {
            await DisplayAlert("Reels", "This feature will be added later.", "OK");
        });

        AddMenuOption(menu, "▤  Documents", async () =>
        {
            await DisplayAlert("Documents", "This feature will be added later.", "OK");
        });

        AddMenuOption(menu, "☷  Forum", async () =>
        {
            await DisplayAlert("Forum", "This feature will be added later.", "OK");
        });

        AddMenuOption(menu, "✎  Note", async () =>
        {
            await DisplayAlert("Notes", "This feature will be added later.", "OK");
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
            FontFamily = BodyFont,
            HorizontalOptions = LayoutOptions.Fill,
            BackgroundColor = Colors.Transparent,
            TextColor = gold,
            CornerRadius = 8,
            HeightRequest = 43,
            Padding = new Thickness(12, 0)
        };

        button.Clicked += async (s, e) =>
        {
            plusMenu.IsVisible = false;
            plusMenu.Opacity = 0;
            await action();
        };

        menu.Children.Add(button);
    }

    // TOP NAVIGATION (BORDERLESS, 5 ITEMS: Home, Friends, Messages, Alerts, Profile)
    private View BuildTopNavigation()
    {
        var navigation = new Grid
        {
            BackgroundColor = cardColor,
            Padding = new Thickness(4, 7),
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
            "Home", "Friends", "Messages", "Alerts", "Profile"
        };

        string[] icons =
        {
            "⌂", "❖", "✉", "🔔", "◉"
        };

        for (int i = 0; i < names.Length; i++)
        {
            string section = names[i];

            var icon = new Label
            {
                Text = icons[i],
                FontSize = 23,
                FontFamily = BodyFont,
                FontAttributes = FontAttributes.Bold,
                TextColor = gold,
                HorizontalTextAlignment = TextAlignment.Center
            };

            var name = new Label
            {
                Text = section,
                FontSize = 11,
                FontFamily = BodyFont,
                TextColor = gold,
                HorizontalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.TailTruncation
            };

            var item = new VerticalStackLayout
            {
                Spacing = 2,
                Padding = new Thickness(0, 3),
                BackgroundColor = Colors.Transparent,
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
                bool wasScrolledDown = homeScrollView != null && homeScrollView.ScrollY > 180;
                if (homeScrollView != null)
                    await homeScrollView.ScrollToAsync(0, 0, true);

                _ = ShowToastAsync("Refreshing feed...");
                await LoadHomePostsAsync(forceRefresh: true, showJumpPillIfScrolled: wasScrolledDown);
                break;

            case "Friends":
                await Navigation.PushAsync(new CommunityPage());
                break;

            case "Messages":
                string currentUid = await sessionService.GetUserIdAsync() ?? string.Empty;
                string currentNickname = await sessionService.GetNicknameAsync();

                if (string.IsNullOrWhiteSpace(currentUid))
                {
                    await DisplayAlert("Session", "Please sign in again to open messages.", "OK");
                    return;
                }

                await Navigation.PushAsync(new MessagesPage(
                    firebaseProjectId: FirebaseConfig.ProjectId,
                    currentUid: currentUid,
                    currentNickname: currentNickname,
                    getIdTokenAsync: sessionService.GetTokenOrEmptyAsync));
                break;

            case "Alerts":
                await Navigation.PushAsync(new NotificationsPage());
                break;

            case "Profile":
                await Navigation.PushAsync(new ProfilePage());
                break;
        }
    }

    // HOME FEED
    private View BuildHomeContent()
    {
        var feed = new VerticalStackLayout
        {
            Spacing = 18,
            Padding = new Thickness(0, 14, 0, 25)
        };

        feed.Children.Add(new VerticalStackLayout
        {
            Spacing = 4,
            Padding = new Thickness(15, 0),
            Children =
            {
                new Label
                {
                    Text = "Home",
                    FontSize = 34,
                    FontFamily = HeadingFont,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = gold
                },
                new Label
                {
                    Text = "Connect. Learn. Grow.",
                    FontSize = 14,
                    FontFamily = BodyFont,
                    TextColor = mutedGold
                }
            }
        });

        feed.Children.Add(BuildStoriesSection());
        feed.Children.Add(postsContainer);

        homeScrollView = new ScrollView
        {
            Content = feed,
            Orientation = ScrollOrientation.Vertical
        };

        homeScrollView.Scrolled += async (s, e) =>
        {
            if (e.ScrollY <= 80 && hasNewPostsWhileScrolled)
            {
                hasNewPostsWhileScrolled = false;
                await jumpToNewPostsPill.FadeTo(0, 120);
                jumpToNewPostsPill.IsVisible = false;
            }
        };

        return homeScrollView;
    }

    // STORIES SECTION (NAMES ONLY APPEAR WHEN USER ADDS STORIES)
    private View BuildStoriesSection()
    {
        return new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                new Label
                {
                    Text = "STORIES",
                    FontSize = 22,
                    FontFamily = HeadingFont,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = gold,
                    CharacterSpacing = 1.2,
                    Margin = new Thickness(15, 0, 0, 0)
                },
                new ScrollView
                {
                    Orientation = ScrollOrientation.Horizontal,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
                    Content = storiesRow
                }
            }
        };
    }

    private void RebuildStories()
    {
        storiesRow.Children.Clear();
        storiesRow.Children.Add(BuildAddStoryItem());
    }

    private View BuildAddStoryItem()
    {
        var circle = new Frame
        {
            WidthRequest = 65,
            HeightRequest = 65,
            CornerRadius = 33,
            Padding = 0,
            HasShadow = false,
            BackgroundColor = cardColor,
            BorderColor = gold,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Content = new Label
            {
                Text = "+",
                FontSize = 27,
                FontFamily = HeadingFont,
                FontAttributes = FontAttributes.Bold,
                TextColor = gold,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            }
        };

        var item = new VerticalStackLayout
        {
            Spacing = 5,
            WidthRequest = 70,
            HorizontalOptions = LayoutOptions.Center,
            Children = { circle }
        };

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (s, e) => await PromptAddStoryAsync();
        item.GestureRecognizers.Add(tap);

        return item;
    }

    private async Task PromptAddStoryAsync()
    {
        string? storyName = await DisplayPromptAsync(
            "Add Story",
            "Enter a name or title for your story:",
            "Add",
            "Cancel",
            "Story name",
            maxLength: 20,
            keyboard: Keyboard.Text);

        if (string.IsNullOrWhiteSpace(storyName))
            return;

        string cleanName = storyName.Trim();
        string initial = cleanName.Substring(0, 1).ToUpper();

        storiesRow.Children.Add(BuildAddedStoryItem(initial, cleanName));
        PlayBubbleSound();
        _ = ShowToastAsync("Story added");
    }

    private View BuildAddedStoryItem(string initial, string name)
    {
        var circle = new Frame
        {
            WidthRequest = 65,
            HeightRequest = 65,
            CornerRadius = 33,
            Padding = 0,
            HasShadow = false,
            BackgroundColor = cardColor,
            BorderColor = gold,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Content = new Label
            {
                Text = initial,
                FontSize = 27,
                FontFamily = HeadingFont,
                FontAttributes = FontAttributes.Bold,
                TextColor = gold,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            }
        };

        var item = new VerticalStackLayout
        {
            Spacing = 5,
            WidthRequest = 70,
            HorizontalOptions = LayoutOptions.Center,
            Children =
            {
                circle,
                new Label
                {
                    Text = name,
                    FontSize = 11,
                    FontFamily = BodyFont,
                    TextColor = gold,
                    HorizontalTextAlignment = TextAlignment.Center,
                    LineBreakMode = LineBreakMode.TailTruncation
                }
            }
        };

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (s, e) =>
            await DisplayAlert(name, "Story preview will be connected later.", "OK");
        item.GestureRecognizers.Add(tap);

        return item;
    }

    // LOAD POSTS
    private async Task LoadHomePostsAsync(
        bool forceRefresh = false,
        bool showJumpPillIfScrolled = false)
    {
        if (isLoading)
            return;

        isLoading = true;

        bool hasExistingPosts = postsContainer.Children.Count > 0;

        if (!hasExistingPosts)
        {
            postsContainer.Children.Add(new ActivityIndicator
            {
                IsRunning = true,
                Color = gold,
                HorizontalOptions = LayoutOptions.Center
            });

            postsContainer.Children.Add(new Label
            {
                Text = "Loading posts...",
                TextColor = gold,
                FontFamily = BodyFont,
                HorizontalTextAlignment = TextAlignment.Center
            });
        }

        try
        {
            string idToken = await sessionService.GetTokenOrEmptyAsync();

            List<CommunityPostItem> posts =
                await postService.GetLatestPostsAsync(forceRefresh, idToken);

            postsContainer.Children.Clear();

            if (posts.Count == 0)
            {
                postsContainer.Children.Add(new Label
                {
                    Text = "No posts yet. Be the first to share something!",
                    TextColor = gold,
                    FontSize = 14,
                    FontFamily = BodyFont,
                    HorizontalTextAlignment = TextAlignment.Center,
                    Margin = new Thickness(15, 25)
                });

                return;
            }

            foreach (CommunityPostItem post in posts)
            {
                postsContainer.Children.Add(BuildPost(post));
            }

            if (showJumpPillIfScrolled && posts.Count > 0)
            {
                hasNewPostsWhileScrolled = true;
                jumpToNewPostsPill.Opacity = 0;
                jumpToNewPostsPill.IsVisible = true;
                _ = jumpToNewPostsPill.FadeTo(1, 180);
            }
        }
        catch (Exception ex)
        {
            if (!hasExistingPosts)
                postsContainer.Children.Clear();

            postsContainer.Children.Add(new Label
            {
                Text = "Could not load posts.",
                TextColor = Color.FromArgb("#FF7777"),
                FontSize = 15,
                FontFamily = BodyFont,
                Margin = new Thickness(15, 5)
            });

            var retryButton = new Button
            {
                Text = "TRY AGAIN",
                BackgroundColor = gold,
                TextColor = navy,
                FontFamily = BodyFont,
                Margin = new Thickness(15, 5)
            };

            retryButton.Clicked += async (s, e) =>
            {
                await LoadHomePostsAsync(forceRefresh: true);
            };

            postsContainer.Children.Add(retryButton);

            System.Diagnostics.Debug.WriteLine(
                "Feed loading error: " + ex);
        }
        finally
        {
            isLoading = false;
        }
    }

    private static string GetResourceTag(CommunityPostItem post)
    {
        if (post.AttachmentNames != null)
        {
            foreach (string name in post.AttachmentNames)
            {
                string ext = System.IO.Path.GetExtension(name);
                if (string.Equals(ext, ".pdf", StringComparison.OrdinalIgnoreCase))
                    return "PDF";
                if (string.Equals(ext, ".doc", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(ext, ".docx", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(ext, ".txt", StringComparison.OrdinalIgnoreCase))
                    return "Notes";
                if (string.Equals(ext, ".ppt", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(ext, ".pptx", StringComparison.OrdinalIgnoreCase))
                    return "Slides";
                if (string.Equals(ext, ".xls", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(ext, ".xlsx", StringComparison.OrdinalIgnoreCase))
                    return "Sheet";
                if (string.Equals(ext, ".jpg", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(ext, ".jpeg", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(ext, ".png", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(ext, ".webp", StringComparison.OrdinalIgnoreCase))
                    return "Photo";
            }
        }

        if (post.AttachmentUrls != null && post.AttachmentUrls.Count > 0)
            return "File";

        if (!string.IsNullOrWhiteSpace(post.Link))
            return "Link";

        return string.Empty;
    }

    // POST DESIGN (SQUIRCLE AVATAR, TAG PILL, DOUBLE-TAP HEART BURST, SYNC PILL, INSTANT LIKES & COMMENTS)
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
                        ? "Zenova Member"
                        : post.Nickname,
                    TextColor = gold,
                    FontSize = 16,
                    FontFamily = BodyFont,
                    FontAttributes = FontAttributes.Bold
                },
                new Label
                {
                    Text = post.InstitutionName + " · " + FormatTime(post.CreatedAt),
                    TextColor = mutedGold,
                    FontSize = 11,
                    FontFamily = BodyFont
                }
            }
        };

        var squircleShape = new RoundRectangle { CornerRadius = 14 };

        Border avatar;

        if (!string.IsNullOrWhiteSpace(post.AuthorPhotoURL) &&
            Uri.TryCreate(post.AuthorPhotoURL, UriKind.Absolute, out Uri? photoUri))
        {
            avatar = new Border
            {
                WidthRequest = 46,
                HeightRequest = 46,
                Padding = 0,
                BackgroundColor = cardColor,
                Stroke = gold.WithAlpha(0.45f),
                StrokeThickness = 1.5,
                StrokeShape = squircleShape,
                Content = new Microsoft.Maui.Controls.Image
                {
                    Source = ImageSource.FromUri(photoUri),
                    Aspect = Aspect.AspectFill,
                    HorizontalOptions = LayoutOptions.Fill,
                    VerticalOptions = LayoutOptions.Fill
                }
            };
        }
        else
        {
            avatar = new Border
            {
                WidthRequest = 46,
                HeightRequest = 46,
                Padding = 0,
                BackgroundColor = gold,
                Stroke = gold.WithAlpha(0.6f),
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = 14 },
                Content = new Label
                {
                    Text = string.IsNullOrWhiteSpace(post.Nickname)
                        ? "?"
                        : post.Nickname.Substring(0, 1).ToUpper(),
                    FontSize = 19,
                    FontFamily = HeadingFont,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = navy,
                    HorizontalTextAlignment = TextAlignment.Center,
                    VerticalTextAlignment = TextAlignment.Center
                }
            };
        }

        string tagText = GetResourceTag(post);
        var headerGrid = new Grid
        {
            Padding = new Thickness(15, 0),
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };

        var leftHeader = new HorizontalStackLayout
        {
            Spacing = 11,
            Children = { avatar, authorDetails }
        };
        headerGrid.Add(leftHeader);
        Grid.SetColumn(leftHeader, 0);

        if (!string.IsNullOrWhiteSpace(tagText))
        {
            var tagPill = new Border
            {
                BackgroundColor = cardColor,
                Stroke = gold.WithAlpha(0.45f),
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = 8 },
                Padding = new Thickness(9, 4),
                VerticalOptions = LayoutOptions.Center,
                Content = new Label
                {
                    Text = tagText,
                    TextColor = gold,
                    FontSize = 10,
                    FontFamily = BodyFont,
                    FontAttributes = FontAttributes.Bold
                }
            };
            headerGrid.Add(tagPill);
            Grid.SetColumn(tagPill, 1);
        }

        var postContent = new VerticalStackLayout
        {
            Spacing = 10
        };

        if (!string.IsNullOrWhiteSpace(post.Text))
        {
            postContent.Children.Add(new Label
            {
                Text = post.Text,
                FontSize = 15,
                FontFamily = BodyFont,
                TextColor = gold,
                LineBreakMode = LineBreakMode.WordWrap,
                Margin = new Thickness(15, 3, 15, 5)
            });
        }

        int currentLikes = post.LikesCount;
        int currentComments = post.CommentsCount;
        bool isLiked = false;
        bool commentsLoaded = false;

        var likesLabel = new Label
        {
            Text = currentLikes + (currentLikes == 1 ? " like" : " likes"),
            TextColor = mutedGold,
            FontSize = 12,
            FontFamily = BodyFont,
            FontAttributes = FontAttributes.Bold
        };

        var commentsLabel = new Label
        {
            Text = currentComments + (currentComments == 1 ? " comment" : " comments"),
            TextColor = mutedGold,
            FontSize = 12,
            FontFamily = BodyFont
        };

        var discussionCountLabel = new Label
        {
            Text = currentComments + (currentComments == 1 ? " comment" : " comments"),
            TextColor = mutedGold,
            FontSize = 12,
            FontFamily = BodyFont,
            HorizontalTextAlignment = TextAlignment.End,
            VerticalTextAlignment = TextAlignment.Center
        };

        var syncBadge = new Border
        {
            BackgroundColor = cardColor,
            Stroke = gold.WithAlpha(0.35f),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 7 },
            Padding = new Thickness(7, 2),
            IsVisible = false,
            Opacity = 0,
            VerticalOptions = LayoutOptions.Center,
            Content = new Label
            {
                Text = "Syncing",
                TextColor = mutedGold,
                FontSize = 10,
                FontFamily = BodyFont
            }
        };

        var statistics = new HorizontalStackLayout
        {
            Spacing = 12,
            Padding = new Thickness(15, 0),
            Children = { likesLabel, commentsLabel, syncBadge }
        };

        var likeButton = new Button
        {
            Text = "♡ Like",
            TextColor = gold,
            BackgroundColor = Colors.Transparent,
            FontSize = 13,
            FontFamily = BodyFont,
            FontAttributes = FontAttributes.Bold,
            Padding = new Thickness(6, 4),
            CornerRadius = 8
        };

        var commentButton = new Button
        {
            Text = "💬 Comment",
            TextColor = gold,
            BackgroundColor = Colors.Transparent,
            FontSize = 13,
            FontFamily = BodyFont,
            Padding = new Thickness(6, 4),
            CornerRadius = 8
        };

        var shareButton = new Button
        {
            Text = "↗ Share",
            TextColor = gold,
            BackgroundColor = Colors.Transparent,
            FontSize = 13,
            FontFamily = BodyFont,
            Padding = new Thickness(6, 4),
            CornerRadius = 8
        };

        shareButton.Clicked += async (s, e) =>
        {
            await DisplayAlert(
                "Share",
                "Post sharing will be connected later.",
                "OK");
        };

        // STYLED COMMENTS SECTION ("COMMENTS" HEADING)
        var commentsListLayout = new VerticalStackLayout
        {
            Spacing = 10
        };

        var emptyCommentsLabel = new Label
        {
            Text = "No comments yet. Start the conversation.",
            TextColor = mutedGold,
            FontSize = 12,
            FontFamily = BodyFont,
            FontAttributes = FontAttributes.Italic
        };

        var commentEntry = new Entry
        {
            Placeholder = "Write a thoughtful comment...",
            PlaceholderColor = mutedGold,
            TextColor = gold,
            BackgroundColor = navy,
            FontSize = 14,
            FontFamily = BodyFont,
            HorizontalOptions = LayoutOptions.Fill
        };

        var sendCommentButton = new Button
        {
            Text = "Post",
            BackgroundColor = gold,
            TextColor = navy,
            FontAttributes = FontAttributes.Bold,
            FontSize = 13,
            FontFamily = BodyFont,
            CornerRadius = 8,
            Padding = new Thickness(14, 0),
            HeightRequest = 40
        };

        var composerRow = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 8,
            Children =
            {
                commentEntry,
                sendCommentButton
            }
        };
        Grid.SetColumn(commentEntry, 0);
        Grid.SetColumn(sendCommentButton, 1);

        var discussionHeader = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            Children =
            {
                new Label
                {
                    Text = "COMMENTS",
                    TextColor = gold,
                    FontSize = 19,
                    FontFamily = HeadingFont,
                    FontAttributes = FontAttributes.Bold,
                    CharacterSpacing = 1,
                    VerticalTextAlignment = TextAlignment.Center
                },
                discussionCountLabel
            }
        };
        Grid.SetColumn(discussionCountLabel, 1);

        var commentsCard = new Border
        {
            BackgroundColor = cardColor,
            Stroke = gold.WithAlpha(0.35f),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = 12
            },
            Padding = new Thickness(14),
            IsVisible = false,
            Opacity = 0,
            Content = new VerticalStackLayout
            {
                Spacing = 12,
                Children =
                {
                    discussionHeader,
                    composerRow,
                    new BoxView
                    {
                        HeightRequest = 1,
                        Color = gold.WithAlpha(0.15f),
                        HorizontalOptions = LayoutOptions.Fill
                    },
                    commentsListLayout
                }
            }
        };

        void UpdateCountsAndLikeUi()
        {
            likesLabel.Text = currentLikes + (currentLikes == 1 ? " like" : " likes");
            string commentTextLabel = currentComments + (currentComments == 1 ? " comment" : " comments");
            commentsLabel.Text = commentTextLabel;
            discussionCountLabel.Text = commentTextLabel;
            likeButton.Text = isLiked ? "♥ Liked" : "♡ Like";
            likeButton.TextColor = isLiked ? Color.FromArgb("#FF6B8A") : gold;
        }

        void TriggerLikeInstant(bool forceLikeOnly = false)
        {
            bool willLike = forceLikeOnly ? true : !isLiked;
            if (forceLikeOnly && isLiked)
            {
                PlayBubbleSound();
                _ = AnimateTapAsync(likeButton);
                return;
            }

            isLiked = willLike;
            currentLikes = Math.Max(0, currentLikes + (isLiked ? 1 : -1));
            UpdateCountsAndLikeUi();

            if (willLike)
                PlayBubbleSound();

            _ = AnimateTapAsync(likeButton);
            _ = SendLikeWithSyncBadgeAsync(post.PostId, syncBadge);
        }

        for (int i = 0; i < post.AttachmentUrls.Count; i++)
        {
            string url = post.AttachmentUrls[i];

            string fileName = i < post.AttachmentNames.Count
                ? post.AttachmentNames[i]
                : "Attachment";

            string extension = System.IO.Path.GetExtension(fileName).ToLowerInvariant();

            bool isImage = new[]
            {
                ".jpg", ".jpeg", ".png", ".webp"
            }.Contains(extension);

            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? attachmentUri))
                continue;

            if (isImage)
            {
                Uri imageUri = attachmentUri;

                var image = new Microsoft.Maui.Controls.Image
                {
                    Source = ImageSource.FromUri(imageUri),
                    Aspect = Aspect.AspectFill,
                    HorizontalOptions = LayoutOptions.Fill,
                    HeightRequest = 340,
                    Margin = new Thickness(0)
                };

                var heartBurst = new Label
                {
                    Text = "♥",
                    FontSize = 68,
                    TextColor = Color.FromArgb("#FF6B8A"),
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    IsVisible = false,
                    Opacity = 0,
                    InputTransparent = true
                };

                var imageOverlay = new Grid
                {
                    HeightRequest = 340,
                    HorizontalOptions = LayoutOptions.Fill,
                    Children = { image, heartBurst }
                };

                var singleTap = new TapGestureRecognizer { NumberOfTapsRequired = 1 };
                singleTap.Tapped += async (s, e) =>
                {
                    if (homeScrollView != null)
                        savedScrollY = homeScrollView.ScrollY;

                    preserveFeedPosition = true;

                    await Navigation.PushModalAsync(
                        new PhotoViewerPage(imageUri));
                };

                var doubleTap = new TapGestureRecognizer { NumberOfTapsRequired = 2 };
                doubleTap.Tapped += (s, e) =>
                {
                    TriggerLikeInstant(forceLikeOnly: true);
                    _ = PlayHeartBurstAsync(heartBurst);
                };

                imageOverlay.GestureRecognizers.Add(doubleTap);
                imageOverlay.GestureRecognizers.Add(singleTap);
                postContent.Children.Add(imageOverlay);
            }
            else
            {
                Uri documentUri = attachmentUri;

                var documentButton = new Button
                {
                    Text = "📄  " + fileName + "  ·  Open",
                    BackgroundColor = cardColor,
                    TextColor = gold,
                    FontFamily = BodyFont,
                    CornerRadius = 8,
                    Margin = new Thickness(15, 0)
                };

                documentButton.Clicked += async (s, e) =>
                {
                    try
                    {
                        await Launcher.Default.OpenAsync(documentUri);
                    }
                    catch
                    {
                        await DisplayAlert(
                            "Document",
                            "Could not open this document.",
                            "OK");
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
                Text = "🔗  Open shared link",
                BackgroundColor = cardColor,
                TextColor = gold,
                FontFamily = BodyFont,
                CornerRadius = 8,
                Margin = new Thickness(15, 0)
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

        // INSTANT LIKE BUTTON
        likeButton.Clicked += (s, e) => TriggerLikeInstant(forceLikeOnly: false);

        // INSTANT COMMENT
        void SubmitInstantComment()
        {
            string commentText = commentEntry.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(commentText))
                return;

            commentEntry.Text = string.Empty;

            if (commentsListLayout.Children.Contains(emptyCommentsLabel))
                commentsListLayout.Children.Remove(emptyCommentsLabel);

            commentsListLayout.Children.Add(
                BuildStyledCommentBubble("You", "Just now", commentText));

            currentComments++;
            UpdateCountsAndLikeUi();

            _ = SendCommentWithSyncBadgeAsync(post.PostId, commentText, syncBadge);
        }

        sendCommentButton.Clicked += (s, e) => SubmitInstantComment();
        commentEntry.Completed += (s, e) => SubmitInstantComment();

        commentButton.Clicked += async (s, e) =>
        {
            commentButton.IsEnabled = false;

            try
            {
                bool opening = !commentsCard.IsVisible;

                if (opening)
                {
                    if (!commentsLoaded)
                    {
                        commentsLoaded = true;
                        if (commentsListLayout.Children.Count == 0)
                            commentsListLayout.Children.Add(emptyCommentsLabel);

                        _ = LoadCommentsInBackgroundAsync(
                            post.PostId,
                            commentsListLayout,
                            emptyCommentsLabel,
                            count =>
                            {
                                currentComments = Math.Max(currentComments, count);
                                UpdateCountsAndLikeUi();
                            });
                    }

                    commentsCard.Opacity = 0;
                    commentsCard.IsVisible = true;
                    await commentsCard.FadeTo(1, 180);
                    commentButton.Text = "✕ Hide";
                }
                else
                {
                    await commentsCard.FadeTo(0, 120);
                    commentsCard.IsVisible = false;
                    commentButton.Text = "💬 Comment";
                }
            }
            finally
            {
                commentButton.IsEnabled = true;
            }
        };

        var actions = new HorizontalStackLayout
        {
            Spacing = 15,
            Padding = new Thickness(12, 0),
            Children =
            {
                likeButton,
                commentButton,
                shareButton
            }
        };

        var postCard = new VerticalStackLayout
        {
            Spacing = 12,
            Padding = new Thickness(0, 8, 0, 12),
            BackgroundColor = Colors.Transparent,
            Children =
            {
                headerGrid,
                postContent,
                statistics,
                actions,
                new VerticalStackLayout
                {
                    Padding = new Thickness(12, 0),
                    Children = { commentsCard }
                }
            }
        };

        _ = LoadInitialActivityAsync(
            post.PostId,
            activity =>
            {
                currentLikes = activity.Likes;
                currentComments = activity.Comments;
                isLiked = activity.IsLiked;
                UpdateCountsAndLikeUi();
            });

        return postCard;
    }

    private static async Task PlayHeartBurstAsync(Label heart)
    {
        try
        {
            heart.Scale = 0.4;
            heart.Opacity = 0;
            heart.IsVisible = true;
            _ = heart.FadeTo(0.95, 110);
            await heart.ScaleTo(1.22, 180, Easing.CubicOut);
            await Task.Delay(140);
            _ = heart.FadeTo(0, 180);
            await heart.ScaleTo(1.4, 180);
            heart.IsVisible = false;
        }
        catch
        {
            heart.IsVisible = false;
        }
    }

    private static async Task AnimateTapAsync(View view)
    {
        try
        {
            await view.ScaleTo(1.15, 85);
            await view.ScaleTo(1.0, 85);
        }
        catch
        {
            // Ignore animation interruptions.
        }
    }

    private async Task SendLikeWithSyncBadgeAsync(string postId, Border syncBadge)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            syncBadge.IsVisible = true;
            syncBadge.Opacity = 0.85;
        });

        try
        {
            await postService.ToggleLikeAsync(postId);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("Background like sync error: " + ex);
        }
        finally
        {
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                try
                {
                    await syncBadge.FadeTo(0, 220);
                    syncBadge.IsVisible = false;
                }
                catch
                {
                    syncBadge.IsVisible = false;
                }
            });
        }
    }

    private async Task SendCommentWithSyncBadgeAsync(
        string postId,
        string commentText,
        Border syncBadge)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            syncBadge.IsVisible = true;
            syncBadge.Opacity = 0.85;
        });

        try
        {
            await postService.AddCommentAsync(
                postId,
                commentText,
                new List<string>(),
                new List<string>(),
                new List<string>());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("Background comment sync error: " + ex);
        }
        finally
        {
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                try
                {
                    await syncBadge.FadeTo(0, 220);
                    syncBadge.IsVisible = false;
                }
                catch
                {
                    syncBadge.IsVisible = false;
                }
            });
        }
    }

    private async Task LoadCommentsInBackgroundAsync(
        string postId,
        VerticalStackLayout commentsListLayout,
        Label emptyCommentsLabel,
        Action<int> onCountLoaded)
    {
        try
        {
            List<CommunityCommentItem> items = await postService.GetCommentsAsync(postId);

            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (items.Count == 0)
                    return;

                commentsListLayout.Children.Clear();

                foreach (CommunityCommentItem item in items)
                {
                    string author = string.IsNullOrWhiteSpace(item.Nickname)
                        ? "Zenova Member"
                        : item.Nickname;

                    commentsListLayout.Children.Add(
                        BuildStyledCommentBubble(
                            author,
                            FormatTime(item.CreatedAt),
                            item.Text));
                }

                onCountLoaded(items.Count);
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("Background comments load error: " + ex);
        }
    }

    private View BuildStyledCommentBubble(string author, string timestamp, string text)
    {
        var initialBadge = new Border
        {
            WidthRequest = 30,
            HeightRequest = 30,
            StrokeShape = new RoundRectangle { CornerRadius = 15 },
            BackgroundColor = gold,
            Stroke = Colors.Transparent,
            VerticalOptions = LayoutOptions.Start,
            Content = new Label
            {
                Text = string.IsNullOrWhiteSpace(author) ? "?" : author[0].ToString().ToUpper(),
                TextColor = navy,
                FontSize = 13,
                FontFamily = HeadingFont,
                FontAttributes = FontAttributes.Bold,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            }
        };

        var bubble = new Border
        {
            BackgroundColor = navy,
            Stroke = gold.WithAlpha(0.18f),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Padding = new Thickness(10, 8),
            HorizontalOptions = LayoutOptions.Fill,
            Content = new VerticalStackLayout
            {
                Spacing = 3,
                Children =
                {
                    new HorizontalStackLayout
                    {
                        Spacing = 6,
                        Children =
                        {
                            new Label
                            {
                                Text = author,
                                TextColor = gold,
                                FontSize = 12,
                                FontFamily = BodyFont,
                                FontAttributes = FontAttributes.Bold
                            },
                            new Label
                            {
                                Text = "· " + timestamp,
                                TextColor = mutedGold,
                                FontSize = 10,
                                FontFamily = BodyFont,
                                VerticalTextAlignment = TextAlignment.Center
                            }
                        }
                    },
                    new Label
                    {
                        Text = text,
                        TextColor = Colors.White,
                        FontSize = 13,
                        FontFamily = BodyFont,
                        LineBreakMode = LineBreakMode.WordWrap
                    }
                }
            }
        };

        var row = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star)
            },
            ColumnSpacing = 8,
            Children =
            {
                initialBadge,
                bubble
            }
        };
        Grid.SetColumn(initialBadge, 0);
        Grid.SetColumn(bubble, 1);

        return row;
    }

    private sealed class PostActivity
    {
        public int Likes { get; set; }
        public int Comments { get; set; }
        public bool IsLiked { get; set; }
    }

    private async Task LoadInitialActivityAsync(
        string postId,
        Action<PostActivity> onLoaded)
    {
        try
        {
            var raw = await postService.GetPostActivityAsync(postId);
            var activity = new PostActivity
            {
                Likes = raw.Likes,
                Comments = raw.Comments,
                IsLiked = raw.IsLiked
            };
            MainThread.BeginInvokeOnMainThread(() => onLoaded(activity));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("Post activity error: " + ex);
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
        private static readonly HttpClient http = new()
        {
            Timeout = TimeSpan.FromSeconds(30)
        };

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
                TextColor = Color.FromArgb("#D4AF37"),
                CornerRadius = 9,
                HorizontalOptions = LayoutOptions.Fill
            };

            reportButton = new Button
            {
                Text = "⚑ Report",
                BackgroundColor = Color.FromArgb("#542D39"),
                TextColor = Color.FromArgb("#D4AF37"),
                CornerRadius = 9,
                HorizontalOptions = LayoutOptions.Fill
            };

            var closeButton = new Button
            {
                Text = "✕ Close",
                BackgroundColor = Color.FromArgb("#26354D"),
                TextColor = Color.FromArgb("#D4AF37"),
                CornerRadius = 9,
                HorizontalOptions = LayoutOptions.Fill
            };

            downloadButton.Clicked += async (s, e) =>
                await DownloadImageAsync();

            reportButton.Clicked += async (s, e) =>
                await ReportImageAsync();

            closeButton.Clicked += async (s, e) =>
                await Navigation.PopModalAsync();

            var image = new Microsoft.Maui.Controls.Image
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
                    "Zenova_" +
                    DateTime.Now.ToString("yyyyMMdd_HHmmss") +
                    extension;

#if ANDROID
                await SaveToAndroidGalleryAsync(
                    bytes,
                    fileName,
                    mimeType);
#else
                string path = System.IO.Path.Combine(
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
                    "The image has been saved to Pictures/Zenova.",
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

            if (resolver == null)
                throw new Exception("Android ContentResolver is unavailable.");

            var values = new ContentValues();
            values.Put("display_name", fileName);
            values.Put("mime_type", mimeType);

            if (Android.OS.Build.VERSION.SdkInt >=
                Android.OS.BuildVersionCodes.Q)
            {
                values.Put(
                    "relative_path",
                    "Pictures/Zenova");
            }

            Android.Net.Uri? imageCollection =
                MediaStore.Images.Media.ExternalContentUri;

            Android.Net.Uri? galleryImageUri =
                resolver.Insert(imageCollection, values);

            if (galleryImageUri == null)
                throw new Exception("Android could not create the gallery file.");

            try
            {
                using System.IO.Stream? output =
                    resolver.OpenOutputStream(galleryImageUri);

                if (output == null)
                    throw new Exception("Could not open the gallery file.");

                await output.WriteAsync(bytes, 0, bytes.Length);
                await output.FlushAsync();
            }
            catch
            {
                resolver.Delete(galleryImageUri, null, null);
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

                attachmentPath = System.IO.Path.Combine(
                    FileSystem.CacheDirectory,
                    "Zenova_Report_" +
                    DateTime.Now.ToString("yyyyMMdd_HHmmss") +
                    extension);

                await File.WriteAllBytesAsync(
                    attachmentPath,
                    bytes);

                var message = new EmailMessage
                {
                    Subject = "Zenova image report",
                    Body =
                        "Hello Superadmin,\n\n" +
                        "I would like to report this image from the Zenova community feed.\n\n" +
                        "Image URL:\n" + imageUri.AbsoluteUri +
                        "\n\nPlease review this image.\n\n" +
                        "Sent from the Zenova app.",
                    To = new List<string>
                    {
                        SuperAdminEmail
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
