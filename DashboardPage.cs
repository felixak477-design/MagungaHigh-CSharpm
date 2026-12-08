using Microsoft.Maui.Controls;

namespace MagungaHigh;

public class DashboardPage : ContentPage
{
    private readonly Grid contentHost;
    private readonly Color navy = Color.FromArgb("#10182B");
    private readonly Color gold = Color.FromArgb("#D4AF37");
    private readonly Color cardColor = Color.FromArgb("#1C263A");

    public DashboardPage()
    {
        Title = "Dashboard";
        BackgroundColor = navy;

        var header = BuildHeader();

        contentHost = new Grid
        {
            Padding = new Thickness(12, 8),
            RowDefinitions =
            {
                new RowDefinition(GridLength.Star)
            }
        };

        contentHost.Add(BuildHomeContent());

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

        mainLayout.Add(contentHost);
        Grid.SetRow(contentHost, 1);

        mainLayout.Add(bottomNavigation);
        Grid.SetRow(bottomNavigation, 2);

        Content = mainLayout;
    }

    private View BuildHeader()
    {
        var header = new Grid
        {
            Padding = new Thickness(15, 12),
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

        var profile = new Button
        {
            Text = "👤",
            FontSize = 20,
            BackgroundColor = cardColor,
            TextColor = Colors.White,
            CornerRadius = 25,
            WidthRequest = 45,
            HeightRequest = 45
        };

        profile.Clicked += (s, e) => ShowSection("Account");

        header.Add(title);
        header.Add(profile);
        Grid.SetColumn(profile, 1);

        return header;
    }

    private View BuildHomeContent()
    {
        var feed = new VerticalStackLayout
        {
            Spacing = 14,
            Padding = new Thickness(0, 5, 0, 20)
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
            TextColor = gold,
            Margin = new Thickness(0, 8, 0, 0)
        });

        feed.Children.Add(BuildPost(
            "School Community",
            "Welcome to the national school community. Connect, learn and share useful information.",
            "Just now"
        ));

        feed.Children.Add(BuildPost(
            "Learning Updates",
            "Use the Learning Centre to access educational materials and revision resources.",
            "Today"
        ));

        return new ScrollView
        {
            Content = feed
        };
    }

    private View BuildLearningCentre()
    {
        var learningButton = new Button
        {
            Text = "OPEN LEARNING CENTRE  →",
            BackgroundColor = gold,
            TextColor = Colors.Black,
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 9,
            HeightRequest = 48
        };

        learningButton.Clicked += async (s, e) =>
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

                    learningButton
                }
            }
        };
    }

    private View BuildCreatePost()
    {
        var postButton = new Button
        {
            Text = "＋  Add a post",
            BackgroundColor = cardColor,
            TextColor = Colors.White,
            BorderColor = gold,
            BorderWidth = 1,
            CornerRadius = 10,
            HeightRequest = 50
        };

        postButton.Clicked += async (s, e) =>
        {
            await DisplayAlert(
                "Community",
                "Post creation will be connected next.",
                "OK");
        };

        return postButton;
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
            await DisplayAlert("Like", "Likes will be connected to the database.", "OK");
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
            await DisplayAlert("Comments", "Comments will be connected next.", "OK");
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
                    new Grid
                    {
                        ColumnDefinitions =
                        {
                            new ColumnDefinition(GridLength.Star),
                            new ColumnDefinition(GridLength.Auto)
                        },

                        Children =
                        {
                            new VerticalStackLayout
                            {
                                Spacing = 3,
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
                                    }
                                }
                            }
                        }
                    },

                    new Label
                    {
                        Text = message,
                        FontSize = 14,
                        TextColor = Colors.White,
                        LineBreakMode = LineBreakMode.WordWrap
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
            Padding = new Thickness(3, 8),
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
            "Friends",
            "Messages",
            "Alerts",
            "Account"
        };

        string[] icons =
        {
            "⌂",
            "♧",
            "✉",
            "♢",
            "☻"
        };

        for (int i = 0; i < names.Length; i++)
        {
            string section = names[i];

            var button = new Button
            {
                Text = icons[i] + "\n" + section,
                FontSize = 11,
                BackgroundColor = Colors.Transparent,
                TextColor = Colors.White,
                Padding = 2,
                CornerRadius = 5
            };

            button.Clicked += (s, e) => ShowSection(section);

            navigation.Add(button);
            Grid.SetColumn(button, i);
        }

        return navigation;
    }

    private void ShowSection(string section)
    {
        View page;

        if (section == "Home")
        {
            page = BuildHomeContent();
        }
        else
        {
            page = new VerticalStackLayout
            {
                Padding = 20,
                VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    new Label
                    {
                        Text = section,
                        FontSize = 26,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = gold,
                        HorizontalTextAlignment = TextAlignment.Center
                    },

                    new Label
                    {
                        Text = section + " features will be connected next.",
                        FontSize = 14,
                        TextColor = Colors.White,
                        HorizontalTextAlignment = TextAlignment.Center
                    }
                }
            };
        }

        contentHost.Clear();
        contentHost.Add(page);
    }
}
