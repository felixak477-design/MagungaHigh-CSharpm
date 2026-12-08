
using Microsoft.Maui.Controls;

namespace MagungaHigh;

public class DashboardPage : ContentPage
{
    private readonly Color navy = Color.FromArgb("#10182B");
    private readonly Color gold = Color.FromArgb("#D4AF37");
    private readonly Color cardColor = Color.FromArgb("#1C263A");

    public DashboardPage()
    {
        Title = "Dashboard";
        BackgroundColor = navy;

        var header = BuildHeader();
        var content = BuildHomeContent();
        var bottomNavigation = BuildBottomNavigation();

        var mainLayout = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto)
            }
        };

        mainLayout.Add(header);
        Grid.SetRow(header, 0);

        mainLayout.Add(content);
        Grid.SetRow(content, 1);

        mainLayout.Add(bottomNavigation);
        Grid.SetRow(bottomNavigation, 2);

        Content = mainLayout;
    }

    private View BuildHeader()
    {
        var header = new Grid
        {
            Padding = new Thickness(15, 10),
            BackgroundColor = Color.FromArgb("#172239"),
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };

        var title = new Label
        {
            Text = "NATIONAL SCHOOL PORTAL",
            FontSize = 17,
            FontAttributes = FontAttributes.Bold,
            TextColor = gold,
            VerticalOptions = LayoutOptions.Center
        };

        var profileButton = new Button
        {
            Text = "●",
            FontSize = 25,
            BackgroundColor = cardColor,
            TextColor = gold,
            CornerRadius = 28,
            WidthRequest = 52,
            HeightRequest = 52,
            Padding = 0
        };

        profileButton.Clicked += async (s, e) =>
        {
            await Navigation.PushAsync(new ProfilePage());
        };

        header.Add(title);
        header.Add(profileButton);
        Grid.SetColumn(profileButton, 1);

        return header;
    }

    private View BuildHomeContent()
    {
        var feed = new VerticalStackLayout
        {
            Spacing = 14,
            Padding = new Thickness(12, 8, 12, 20)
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
            Text = "Welcome to your school community.",
            FontSize = 13,
            TextColor = Colors.LightGray
        });

        feed.Children.Add(BuildLearningCentre());
        feed.Children.Add(BuildCreatePost());

        feed.Children.Add(new Label
        {
            Text = "Community Feed",
            FontSize = 19,
            FontAttributes = FontAttributes.Bold,
            TextColor = gold
        });

        feed.Children.Add(BuildPost(
            "School Community",
            "Welcome to the national school community. Connect, learn and share useful information.",
            "Just now"
        ));

        feed.Children.Add(BuildPost(
            "Learning Updates",
            "Use the Learning Centre to access educational materials, notes and revision resources.",
            "Today"
        ));

        return new ScrollView
        {
            Content = feed
        };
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
            HeightRequest = 48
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
            Padding = 15,
            HasShadow = false,
            Content = new VerticalStackLayout
            {
                Spacing = 10,
                Children =
                {
                    new Label
                    {
                        Text = "📚 Learning Centre",
                        FontSize = 19,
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

    private View BuildCreatePost()
    {
        var button = new Button
        {
            Text = "＋  Add a post",
            BackgroundColor = cardColor,
            TextColor = Colors.White,
            BorderColor = gold,
            BorderWidth = 1,
            CornerRadius = 10,
            HeightRequest = 50
        };

        button.Clicked += async (s, e) =>
        {
            await Navigation.PushAsync(new CommunityPage());
        };

        return button;
    }

    private View BuildPost(
        string author,
        string message,
        string time)
    {
        var likeButton = new Button
        {
            Text = "♡ Like",
            BackgroundColor = Colors.Transparent,
            TextColor = gold,
            FontSize = 14
        };

        likeButton.Clicked += async (s, e) =>
        {
            await DisplayAlert(
                "Like",
                "Likes will be connected to the database.",
                "OK");
        };

        var commentButton = new Button
        {
            Text = "Comment",
            BackgroundColor = Colors.Transparent,
            TextColor = Colors.White,
            FontSize = 14
        };

        commentButton.Clicked += async (s, e) =>
        {
            await DisplayAlert(
                "Comments",
                "Comments will be connected next.",
                "OK");
        };

        return new Frame
        {
            BackgroundColor = cardColor,
            BorderColor = Color.FromArgb("#344158"),
            CornerRadius = 12,
            Padding = 14,
            HasShadow = false,
            Content = new VerticalStackLayout
            {
                Spacing = 10,
                Children =
                {
                    new Label
                    {
                        Text = author,
                        FontAttributes = FontAttributes.Bold,
                        FontSize = 15,
                        TextColor = Colors.White
                    },
                    new Label
                    {
                        Text = time,
                        FontSize = 11,
                        TextColor = Colors.LightGray
                    },
                    new Label
                    {
                        Text = message,
                        FontSize = 14,
                        TextColor = Colors.White
                    },
                    new BoxView
                    {
                        HeightRequest = 1,
                        Color = Color.FromArgb("#344158")
                    },
                    new HorizontalStackLayout
                    {
                        Spacing = 15,
                        Children =
                        {
                            likeButton,
                            commentButton
                        }
                    }
                }
            }
        };
    }

    private View BuildBottomNavigation()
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
            "Home",
            "Community",
            "Messages",
            "Notifications",
            "Profile"
        };

        string[] icons =
        {
            "⌂",
            "◎",
            "✉",
            "♢",
            "●"
        };

        for (int i = 0; i < names.Length; i++)
        {
            string section = names[i];

            var icon = new Label
            {
                Text = icons[i],
                FontSize = 27,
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
                Padding = new Thickness(0, 5),
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill,
                Children =
                {
                    icon,
                    name
                }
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
                break;

            case "Community":
                await Navigation.PushAsync(new CommunityPage());
                break;

            case "Messages":
                await Navigation.PushAsync(new MessagesPage());
                break;

            case "Notifications":
                await Navigation.PushAsync(new NotificationsPage());
                break;

            case "Profile":
                await Navigation.PushAsync(new ProfilePage());
                break;
        }
    }
}
