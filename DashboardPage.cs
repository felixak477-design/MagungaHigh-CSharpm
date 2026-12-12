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
                    HorizontalScrollBarVis
