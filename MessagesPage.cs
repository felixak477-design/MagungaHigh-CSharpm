using Microsoft.Maui.Controls;
using System;
using System.Threading.Tasks;

namespace MagungaHigh;

public class MessagesPage : ContentPage
{
    private readonly Color navy = Color.FromArgb("#10182B");
    private readonly Color gold = Color.FromArgb("#D4AF37");
    private readonly Color muted = Color.FromArgb("#AAB3C2");
    private readonly Color cardColor = Color.FromArgb("#1C263A");

    private VerticalStackLayout chatList = null!;
    private VerticalStackLayout menuPanel = null!;

    public MessagesPage()
    {
        Title = "Messages";
        BackgroundColor = navy;

        chatList = new VerticalStackLayout
        {
            Spacing = 0
        };

        menuPanel = BuildCompactMenu();
        menuPanel.IsVisible = false;
        menuPanel.Opacity = 0;

        var menuButton = new Button
        {
            Text = "⋮",
            FontSize = 27,
            BackgroundColor = Colors.Transparent,
            TextColor = gold,
            WidthRequest = 42,
            HeightRequest = 42,
            Padding = 0
        };

        menuButton.Clicked += async (s, e) =>
        {
            await ToggleMenuAsync();
        };

        var header = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            Padding = new Thickness(14, 8),
            BackgroundColor = navy
        };

        var headerTitle = new Label
        {
            Text = "Messages",
            FontSize = 25,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.White,
            VerticalOptions = LayoutOptions.Center
        };

        header.Add(headerTitle);
        header.Add(menuButton);
        Grid.SetColumn(menuButton, 1);

        var menuArea = new Grid
        {
            Padding = new Thickness(0, 0, 12, 5),
            BackgroundColor = navy
        };

        menuArea.Add(menuPanel);
        menuPanel.HorizontalOptions = LayoutOptions.End;

        var chatScroll = new ScrollView
        {
            Content = chatList
        };

        var divider = new BoxView
        {
            HeightRequest = 1,
            Color = Color.FromArgb("#26354D")
        };

        var rootGrid = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star)
            }
        };

        rootGrid.Add(header);
        rootGrid.Add(menuArea);
        rootGrid.Add(divider);
        rootGrid.Add(chatScroll);

        Grid.SetRow(header, 0);
        Grid.SetRow(menuArea, 1);
        Grid.SetRow(divider, 2);
        Grid.SetRow(chatScroll, 3);

        Content = rootGrid;
    }

    // COMPACT NAVY POPUP MENU

    private VerticalStackLayout BuildCompactMenu()
    {
        var panel = new VerticalStackLayout
        {
            WidthRequest = 195,
            Spacing = 2,
            Padding = new Thickness(7),
            BackgroundColor = cardColor
        };

        AddMenuItem(
            panel,
            "＋  New Group Chat",
            async () =>
            {
                await ShowFeature(
                    "New Group Chat",
                    "Create a group and invite members.");
            });

        AddMenuItem(
            panel,
            "Blocked Accounts",
            async () =>
            {
                await ShowFeature(
                    "Blocked Accounts",
                    "Your blocked accounts will appear here.");
            });

        AddMenuItem(
            panel,
            "Muted Accounts",
            async () =>
            {
                await ShowFeature(
                    "Muted Accounts",
                    "Your muted conversations will appear here.");
            });

        AddMenuItem(
            panel,
            "Archived Chats",
            async () =>
            {
                await ShowFeature(
                    "Archived Chats",
                    "Your archived conversations will appear here.");
            });

        return panel;
    }

    private void AddMenuItem(
        VerticalStackLayout panel,
        string title,
        Func<Task> action)
    {
        var button = new Button
        {
            Text = title,
            FontSize = 12,
            HeightRequest = 34,
            Padding = new Thickness(9, 0),
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Center,
            BackgroundColor = Colors.Transparent,
            TextColor = Colors.White,
            CornerRadius = 5
        };

        button.Clicked += async (s, e) =>
        {
            menuPanel.IsVisible = false;
            menuPanel.Opacity = 0;

            await action();
        };

        panel.Children.Add(button);

        panel.Children.Add(new BoxView
        {
            HeightRequest = 1,
            Color = Color.FromArgb("#344158"),
            Margin = new Thickness(5, 0)
        });
    }

    private async Task ToggleMenuAsync()
    {
        if (menuPanel.IsVisible)
        {
            await menuPanel.FadeTo(0, 120);
            menuPanel.IsVisible = false;
        }
        else
        {
            menuPanel.IsVisible = true;
            await menuPanel.FadeTo(1, 150);
        }
    }

    private async Task ShowFeature(
        string title,
        string message)
    {
        await DisplayAlert(title, message, "OK");
    }

    // CHAT LIST

    public void AddChat(
        string name,
        string lastMessage,
        string time,
        int unread = 0)
    {
        var avatar = new Label
        {
            Text = !string.IsNullOrWhiteSpace(name)
                ? name.Substring(0, 1).ToUpper()
                : "?",

            FontSize = 21,
            FontAttributes = FontAttributes.Bold,
            TextColor = navy,
            BackgroundColor = gold,
            WidthRequest = 48,
            HeightRequest = 48,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
            VerticalOptions = LayoutOptions.Center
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
                HorizontalTextAlignment = TextAlignment.Center,
                Padding = new Thickness(6, 2),
                HorizontalOptions = LayoutOptions.End
            });
        }

        var row = new Grid
        {
            Padding = new Thickness(14, 12),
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
                "OK");
        };

        row.GestureRecognizers.Add(tap);

        chatList.Children.Add(row);

        chatList.Children.Add(new BoxView
        {
            HeightRequest = 1,
            Color = Color.FromArgb("#26354D"),
            Margin = new Thickness(74, 0, 0, 0)
        });
    }
}
