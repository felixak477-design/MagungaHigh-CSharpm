using Microsoft.Maui.Controls;

namespace MagungaHigh;

public class MessagesPage : ContentPage
{
    private readonly Color navy =
        Color.FromArgb("#101820");

    private readonly Color gold =
        Color.FromArgb("#D4AF37");

    private readonly Color muted =
        Color.FromArgb("#AAB3C2");

    private VerticalStackLayout chatList;

    public MessagesPage()
    {
        Title = "Messages";
        BackgroundColor = navy;

        chatList = new VerticalStackLayout
        {
            Spacing = 0
        };

        var menuButton = new Button
        {
            Text = "⋮",
            FontSize = 29,
            BackgroundColor = Colors.Transparent,
            TextColor = gold,
            WidthRequest = 45,
            HeightRequest = 45
        };

        menuButton.Clicked += ShowMenu;

        var header = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            Padding = new Thickness(16, 12)
        };

        header.Add(new Label
        {
            Text = "Messages",
            FontSize = 27,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.White,
            VerticalOptions = LayoutOptions.Center
        });

        header.Add(menuButton);
        Grid.SetColumn(menuButton, 1);

        Content = new VerticalStackLayout
        {
            Spacing = 0,
            Children =
            {
                header,

                new BoxView
                {
                    HeightRequest = 1,
                    Color = Color.FromArgb("#263343")
                },

                new ScrollView
                {
                    Content = chatList
                }
            }
        };
    }

    private void ShowMenu(object? sender, EventArgs e)
    {
        string[] options =
        {
            "New Group Chat",
            "Blocked Accounts",
            "Muted Accounts",
            "Archived Chats"
        };

        DisplayActionSheet(
            "Messages Options",
            "Cancel",
            null,
            options
        ).ContinueWith(async result =>
        {
            string selected = result.Result ?? "";

            await MainThread.InvokeOnMainThreadAsync(
                async () =>
                {
                    switch (selected)
                    {
                        case "New Group Chat":
                            await ShowFeature(
                                "New Group Chat",
                                "Create a group and invite students."
                            );
                            break;

                        case "Blocked Accounts":
                            await ShowFeature(
                                "Blocked Accounts",
                                "Your blocked accounts will appear here."
                            );
                            break;

                        case "Muted Accounts":
                            await ShowFeature(
                                "Muted Accounts",
                                "Your muted conversations will appear here."
                            );
                            break;

                        case "Archived Chats":
                            await ShowFeature(
                                "Archived Chats",
                                "Your archived conversations will appear here."
                            );
                            break;
                    }
                }
            );
        });
    }

    private async Task ShowFeature(
        string title,
        string message)
    {
        await DisplayAlert(title, message, "OK");
    }

    public void AddChat(
        string name,
        string lastMessage,
        string time,
        int unread = 0)
    {
        var avatar = new Label
        {
            Text = name.Length > 0
                ? name.Substring(0, 1).ToUpper()
                : "?",
            FontSize = 21,
            FontAttributes = FontAttributes.Bold,
            TextColor = navy,
            BackgroundColor = gold,
            WidthRequest = 50,
            HeightRequest = 50,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center
        };

        var details = new VerticalStackLayout
        {
            Spacing = 5,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label
                {
                    Text = name,
                    TextColor = Colors.White,
                    FontSize = 15,
                    FontAttributes = FontAttributes.Bold
                },

                new Label
                {
                    Text = lastMessage,
                    TextColor = muted,
                    FontSize = 12,
                    MaxLines = 1,
                    LineBreakMode = LineBreakMode.TailTruncation
                }
            }
        };

        var rightSide = new VerticalStackLayout
        {
            Spacing = 5,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Center
        };

        rightSide.Children.Add(new Label
        {
            Text = time,
            FontSize = 10,
            TextColor = muted
        });

        if (unread > 0)
        {
            rightSide.Children.Add(new Label
            {
                Text = unread.ToString(),
                FontSize = 11,
                TextColor = Colors.Black,
                BackgroundColor = gold,
                HorizontalTextAlignment = TextAlignment.Center
            });
        }

        var row = new Grid
        {
            Padding = new Thickness(14, 13),
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 12
        };

        row.Add(avatar);
        row.Add(details, 1);
        row.Add(rightSide, 2);

        var tap = new TapGestureRecognizer();

        tap.Tapped += async (s, e) =>
        {
            await DisplayAlert(
                name,
                "The chat conversation will be connected next.",
                "OK"
            );
        };

        row.GestureRecognizers.Add(tap);

        chatList.Children.Add(row);

        chatList.Children.Add(new BoxView
        {
            HeightRequest = 1,
            Color = Color.FromArgb("#263343"),
            Margin = new Thickness(76, 0, 0, 0)
        });
    }
}
