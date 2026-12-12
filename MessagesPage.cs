using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MagungaHigh;

public class MessagesPage : ContentPage
{
    private readonly Color navy = Color.FromArgb("#10182B");
    private readonly Color gold = Color.FromArgb("#D4AF37");
    private readonly Color muted = Color.FromArgb("#AAB3C2");
    private readonly Color mutedGold = Color.FromArgb("#C6A94A");
    private readonly Color cardColor = Color.FromArgb("#1C263A");
    private readonly Color elevatedCard = Color.FromArgb("#233049");

    private const string HeadingFont = "Serif";
    private const string BodyFont = "SansSerif";

    private sealed class ChatEntryModel
    {
        public required string Name { get; init; }
        public required string LastMessage { get; set; }
        public required string Time { get; set; }
        public int Unread { get; set; }
        public bool IsSent { get; set; }
        public bool IsRead { get; set; }
        public required Border CardView { get; init; }
        public required Label LastMessageLabel { get; init; }
        public required Label TimeLabel { get; init; }
        public required Label TickLabel { get; init; }
        public List<ConversationMessage> Thread { get; } = new();
    }

    private sealed class ConversationMessage
    {
        public required string Sender { get; init; }
        public required string Text { get; init; }
        public required string Time { get; init; }
        public bool IsOutgoing { get; init; }
        public bool IsSent { get; set; }
        public bool IsRead { get; set; }
    }

    private readonly List<ChatEntryModel> chats = new();
    private readonly VerticalStackLayout chatList;
    private readonly VerticalStackLayout emptyStateView;
    private readonly Grid menuOverlay;
    private readonly Border menuPanel;
    private readonly Entry searchEntry;
    private readonly Label liveStatusLabel;
    private readonly Border liveBadge;

    private Button? menuButtonRef;
    private Button? autoSyncMenuButton;

    private string activeFilter = "All";
    private string searchQuery = string.Empty;
    private bool isTogglingMenu;
    private bool autoSyncEnabled = true;
    private CancellationTokenSource? liveSyncCts;

    private readonly Button allFilterButton;
    private readonly Button unreadFilterButton;
    private readonly Button groupsFilterButton;

    public MessagesPage()
    {
        Title = "Messages";
        BackgroundColor = navy;
        NavigationPage.SetHasNavigationBar(this, false);

        chatList = new VerticalStackLayout
        {
            Spacing = 8,
            Padding = new Thickness(14, 6, 14, 88)
        };

        emptyStateView = new VerticalStackLayout
        {
            Spacing = 6,
            Padding = new Thickness(24, 48),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            IsVisible = false,
            Children =
            {
                new Label
                {
                    Text = "✉",
                    FontSize = 32,
                    TextColor = mutedGold,
                    HorizontalTextAlignment = TextAlignment.Center
                },
                new Label
                {
                    Text = "No conversations match",
                    FontSize = 18,
                    FontFamily = HeadingFont,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Colors.White,
                    HorizontalTextAlignment = TextAlignment.Center
                },
                new Label
                {
                    Text = "Try another name, keyword, or filter.",
                    FontSize = 13,
                    FontFamily = BodyFont,
                    TextColor = muted,
                    HorizontalTextAlignment = TextAlignment.Center
                }
            }
        };

        liveStatusLabel = new Label
        {
            Text = "● Live",
            FontSize = 11,
            FontFamily = BodyFont,
            FontAttributes = FontAttributes.Bold,
            TextColor = gold,
            VerticalTextAlignment = TextAlignment.Center
        };

        liveBadge = new Border
        {
            BackgroundColor = elevatedCard,
            Stroke = gold.WithAlpha(0.45f),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Padding = new Thickness(8, 3),
            VerticalOptions = LayoutOptions.Center,
            Content = liveStatusLabel
        };

        menuPanel = BuildCompactMenu();
        menuPanel.IsVisible = false;
        menuPanel.Opacity = 0;

        searchEntry = new Entry
        {
            Placeholder = "Search chats or messages...",
            PlaceholderColor = muted,
            TextColor = Colors.White,
            FontSize = 14,
            FontFamily = BodyFont,
            BackgroundColor = Colors.Transparent,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Center
        };

        searchEntry.TextChanged += (s, e) =>
        {
            searchQuery = e.NewTextValue?.Trim() ?? string.Empty;
            ApplyFilters();
        };

        allFilterButton = CreateFilterChip("All");
        unreadFilterButton = CreateFilterChip("Unread");
        groupsFilterButton = CreateFilterChip("Groups");
        UpdateFilterChipStyles();

        var header = BuildHeader();
        var searchBar = BuildSearchBar();
        var filterRow = BuildFilterRow();

        var chatScroll = new ScrollView
        {
            Orientation = ScrollOrientation.Vertical,
            Content = new VerticalStackLayout
            {
                Spacing = 0,
                Children =
                {
                    chatList,
                    emptyStateView
                }
            }
        };

        var newChatButton = new Button
        {
            Text = "✎  New Chat",
            FontSize = 13,
            FontFamily = BodyFont,
            FontAttributes = FontAttributes.Bold,
            TextColor = navy,
            BackgroundColor = gold,
            CornerRadius = 20,
            Padding = new Thickness(18, 0),
            HeightRequest = 42,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.End,
            Margin = new Thickness(0, 0, 16, 18),
            Shadow = new Shadow
            {
                Brush = new SolidColorBrush(gold),
                Offset = new Point(0, 3),
                Radius = 10,
                Opacity = 0.35f
            }
        };

        newChatButton.Clicked += async (s, e) =>
        {
            string? recipient = await DisplayPromptAsync(
                "New Chat",
                "Enter member or group name:",
                "Start",
                "Cancel",
                "Name",
                maxLength: 40,
                keyboard: Keyboard.Text);

            if (!string.IsNullOrWhiteSpace(recipient))
            {
                AddChat(
                    recipient.Trim(),
                    "Started a conversation",
                    "Just now",
                    unread: 0,
                    isSent: true,
                    isRead: false);
            }
        };

        var mainStack = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star)
            }
        };

        mainStack.Add(header);
        Grid.SetRow(header, 0);

        mainStack.Add(searchBar);
        Grid.SetRow(searchBar, 1);

        mainStack.Add(filterRow);
        Grid.SetRow(filterRow, 2);

        mainStack.Add(chatScroll);
        Grid.SetRow(chatScroll, 3);

        menuOverlay = new Grid
        {
            Padding = new Thickness(0, 56, 14, 0),
            InputTransparent = false,
            IsVisible = false,
            Children = { menuPanel }
        };

        var backdropTap = new TapGestureRecognizer();
        backdropTap.Tapped += async (s, e) =>
        {
            await CloseMenuAsync();
            menuOverlay.IsVisible = false;
        };
        menuOverlay.GestureRecognizers.Add(backdropTap);

        menuButtonRef!.Clicked += async (s, e) =>
        {
            if (menuPanel.IsVisible)
            {
                await CloseMenuAsync();
                menuOverlay.IsVisible = false;
            }
            else
            {
                menuOverlay.IsVisible = true;
                await OpenMenuAsync();
            }
        };

        var root = new Grid();
        root.Children.Add(mainStack);
        root.Children.Add(newChatButton);
        root.Children.Add(menuOverlay);

        Content = root;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        StartLiveSyncLoop();
    }

    protected override void OnDisappearing()
    {
        StopLiveSyncLoop();
        base.OnDisappearing();
    }

    private void StartLiveSyncLoop()
    {
        StopLiveSyncLoop();
        if (!autoSyncEnabled)
        {
            liveStatusLabel.Text = "○ Paused";
            liveStatusLabel.TextColor = muted;
            return;
        }

        liveSyncCts = new CancellationTokenSource();
        CancellationToken token = liveSyncCts.Token;

        liveStatusLabel.Text = "● Live";
        liveStatusLabel.TextColor = gold;

        _ = Task.Run(async () =>
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(4000, token);
                    if (token.IsCancellationRequested)
                        break;

                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        RefreshLiveTickStates();
                    });
                }
                catch (TaskCanceledException)
                {
                    break;
                }
                catch
                {
                    // Ignore transient loop errors.
                }
            }
        }, token);
    }

    private void StopLiveSyncLoop()
    {
        liveSyncCts?.Cancel();
        liveSyncCts?.Dispose();
        liveSyncCts = null;
    }

    private void RefreshLiveTickStates()
    {
        bool changed = false;

        foreach (ChatEntryModel chat in chats)
        {
            if (chat.IsSent && !chat.IsRead)
            {
                chat.IsRead = true;
                UpdateTickDisplay(chat.TickLabel, isSent: true, isRead: true);
                changed = true;
            }

            foreach (ConversationMessage msg in chat.Thread)
            {
                if (msg.IsOutgoing && msg.IsSent && !msg.IsRead)
                {
                    msg.IsRead = true;
                }
            }
        }

        if (changed)
        {
            liveStatusLabel.Text = "● Synced";
            liveStatusLabel.TextColor = gold;
        }
    }

    private static string FormatDeliveryTick(bool isSent, bool isRead)
    {
        if (isRead)
            return "✓✓";
        if (isSent)
            return "✓";
        return string.Empty;
    }

    private void UpdateTickDisplay(Label tickLabel, bool isSent, bool isRead)
    {
        string text = FormatDeliveryTick(isSent, isRead);
        tickLabel.Text = text;
        tickLabel.IsVisible = !string.IsNullOrEmpty(text);
        tickLabel.TextColor = isRead ? gold : muted;
    }

    private View BuildHeader()
    {
        var backButton = new Button
        {
            Text = "←",
            FontSize = 20,
            FontFamily = BodyFont,
            FontAttributes = FontAttributes.Bold,
            TextColor = gold,
            BackgroundColor = cardColor,
            CornerRadius = 12,
            WidthRequest = 38,
            HeightRequest = 38,
            Padding = 0,
            VerticalOptions = LayoutOptions.Center
        };

        backButton.Clicked += async (s, e) =>
        {
            if (Navigation.NavigationStack.Count > 1)
                await Navigation.PopAsync();
        };

        var headerTitle = new Label
        {
            Text = "Messages",
            FontSize = 28,
            FontFamily = HeadingFont,
            FontAttributes = FontAttributes.Bold,
            TextColor = gold,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(10, 0, 4, 0)
        };

        menuButtonRef = new Button
        {
            Text = "⋮",
            FontSize = 24,
            FontFamily = BodyFont,
            FontAttributes = FontAttributes.Bold,
            BackgroundColor = cardColor,
            TextColor = gold,
            CornerRadius = 12,
            WidthRequest = 38,
            HeightRequest = 38,
            Padding = 0,
            VerticalOptions = LayoutOptions.Center
        };

        var leftGroup = new HorizontalStackLayout
        {
            Spacing = 2,
            VerticalOptions = LayoutOptions.Center,
            Children = { backButton, headerTitle, liveBadge }
        };

        var header = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            Padding = new Thickness(14, 12, 14, 8),
            BackgroundColor = navy
        };

        header.Add(leftGroup);
        Grid.SetColumn(leftGroup, 0);

        header.Add(menuButtonRef);
        Grid.SetColumn(menuButtonRef, 1);

        return header;
    }

    private View BuildSearchBar()
    {
        var searchIcon = new Label
        {
            Text = "⌕",
            FontSize = 18,
            TextColor = mutedGold,
            VerticalOptions = LayoutOptions.Center
        };

        var clearButton = new Button
        {
            Text = "✕",
            FontSize = 12,
            TextColor = muted,
            BackgroundColor = Colors.Transparent,
            WidthRequest = 28,
            HeightRequest = 28,
            Padding = 0,
            VerticalOptions = LayoutOptions.Center
        };

        clearButton.Clicked += (s, e) =>
        {
            searchEntry.Text = string.Empty;
        };

        var innerGrid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 8
        };

        innerGrid.Add(searchIcon);
        Grid.SetColumn(searchIcon, 0);

        innerGrid.Add(searchEntry);
        Grid.SetColumn(searchEntry, 1);

        innerGrid.Add(clearButton);
        Grid.SetColumn(clearButton, 2);

        return new Border
        {
            BackgroundColor = cardColor,
            Stroke = gold.WithAlpha(0.22f),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            Padding = new Thickness(12, 2, 6, 2),
            Margin = new Thickness(14, 4, 14, 8),
            Content = innerGrid
        };
    }

    private View BuildFilterRow()
    {
        return new HorizontalStackLayout
        {
            Spacing = 8,
            Padding = new Thickness(14, 0, 14, 8),
            Children =
            {
                allFilterButton,
                unreadFilterButton,
                groupsFilterButton
            }
        };
    }

    private Button CreateFilterChip(string label)
    {
        var button = new Button
        {
            Text = label,
            FontSize = 12,
            FontFamily = BodyFont,
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 14,
            HeightRequest = 32,
            Padding = new Thickness(14, 0)
        };

        button.Clicked += (s, e) =>
        {
            activeFilter = label;
            UpdateFilterChipStyles();
            ApplyFilters();
        };

        return button;
    }

    private void UpdateFilterChipStyles()
    {
        StyleChip(allFilterButton, activeFilter == "All");
        StyleChip(unreadFilterButton, activeFilter == "Unread");
        StyleChip(groupsFilterButton, activeFilter == "Groups");
    }

    private void StyleChip(Button button, bool isSelected)
    {
        button.BackgroundColor = isSelected ? gold : cardColor;
        button.TextColor = isSelected ? navy : muted;
    }

    private void ApplyFilters()
    {
        chatList.Children.Clear();

        IEnumerable<ChatEntryModel> filtered = chats;

        if (activeFilter == "Unread")
        {
            filtered = filtered.Where(c => c.Unread > 0);
        }
        else if (activeFilter == "Groups")
        {
            filtered = filtered.Where(c =>
                c.Name.Contains("Group", StringComparison.OrdinalIgnoreCase) ||
                c.Name.Contains("Class", StringComparison.OrdinalIgnoreCase) ||
                c.Name.Contains("Club", StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            filtered = filtered.Where(c =>
                c.Name.Contains(searchQuery, StringComparison.OrdinalIgnoreCase) ||
                c.LastMessage.Contains(searchQuery, StringComparison.OrdinalIgnoreCase));
        }

        List<ChatEntryModel> results = filtered.ToList();

        foreach (ChatEntryModel item in results)
        {
            chatList.Children.Add(item.CardView);
        }

        emptyStateView.IsVisible = results.Count == 0;
    }

    private Border BuildCompactMenu()
    {
        var itemsStack = new VerticalStackLayout
        {
            Spacing = 2
        };

        autoSyncMenuButton = CreateMenuButton(
            autoSyncEnabled ? "● Auto-Sync: ON" : "○ Auto-Sync: OFF",
            async () =>
            {
                autoSyncEnabled = !autoSyncEnabled;
                autoSyncMenuButton.Text = autoSyncEnabled ? "● Auto-Sync: ON" : "○ Auto-Sync: OFF";
                StartLiveSyncLoop();
                await Task.CompletedTask;
            });

        (string Title, Func<Task> Action)[] menuItems =
        {
            ("＋  New Group Chat", () => ShowFeature("New Group Chat", "Create a group and invite members.")),
            ("⚑  Blocked Accounts", () => ShowFeature("Blocked Accounts", "Your blocked accounts will appear here.")),
            ("🔇  Muted Accounts", () => ShowFeature("Muted Accounts", "Your muted conversations will appear here.")),
            ("▤  Archived Chats", () => ShowFeature("Archived Chats", "Your archived conversations will appear here."))
        };

        itemsStack.Children.Add(autoSyncMenuButton);
        itemsStack.Children.Add(CreateMenuDivider());

        for (int i = 0; i < menuItems.Length; i++)
        {
            var (title, action) = menuItems[i];
            itemsStack.Children.Add(CreateMenuButton(title, action));

            if (i < menuItems.Length - 1)
            {
                itemsStack.Children.Add(CreateMenuDivider());
            }
        }

        return new Border
        {
            WidthRequest = 210,
            Padding = new Thickness(6),
            BackgroundColor = elevatedCard,
            Stroke = gold.WithAlpha(0.35f),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Start,
            Shadow = new Shadow
            {
                Brush = new SolidColorBrush(Colors.Black),
                Offset = new Point(0, 6),
                Radius = 14,
                Opacity = 0.45f
            },
            Content = itemsStack
        };
    }

    private BoxView CreateMenuDivider()
    {
        return new BoxView
        {
            HeightRequest = 1,
            Color = gold.WithAlpha(0.14f),
            Margin = new Thickness(8, 1)
        };
    }

    private Button CreateMenuButton(string title, Func<Task> action)
    {
        var button = new Button
        {
            Text = title,
            FontSize = 13,
            FontFamily = BodyFont,
            HeightRequest = 38,
            Padding = new Thickness(10, 0),
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Center,
            BackgroundColor = Colors.Transparent,
            TextColor = Colors.White,
            CornerRadius = 8
        };

        button.Clicked += async (s, e) =>
        {
            menuPanel.IsVisible = false;
            menuPanel.Opacity = 0;
            menuOverlay.IsVisible = false;
            await action();
        };

        return button;
    }

    private async Task OpenMenuAsync()
    {
        if (isTogglingMenu)
            return;

        isTogglingMenu = true;
        try
        {
            menuPanel.Opacity = 0;
            menuPanel.IsVisible = true;
            await menuPanel.FadeTo(1, 150);
        }
        finally
        {
            isTogglingMenu = false;
        }
    }

    private async Task CloseMenuAsync()
    {
        if (isTogglingMenu || !menuPanel.IsVisible)
            return;

        isTogglingMenu = true;
        try
        {
            await menuPanel.FadeTo(0, 120);
            menuPanel.IsVisible = false;
        }
        finally
        {
            isTogglingMenu = false;
        }
    }

    private async Task ShowFeature(string title, string message)
    {
        await DisplayAlert(title, message, "OK");
    }

    public void AddChat(
        string name,
        string lastMessage,
        string time,
        int unread = 0,
        bool isSent = false,
        bool isRead = false)
    {
        string initial = !string.IsNullOrWhiteSpace(name)
            ? name.Substring(0, 1).ToUpper()
            : "?";

        var avatar = new Border
        {
            WidthRequest = 50,
            HeightRequest = 50,
            Padding = 0,
            BackgroundColor = unread > 0 ? gold : elevatedCard,
            Stroke = gold.WithAlpha(unread > 0 ? 0.9f : 0.35f),
            StrokeThickness = 1.2,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            VerticalOptions = LayoutOptions.Center,
            Content = new Label
            {
                Text = initial,
                FontSize = 20,
                FontFamily = HeadingFont,
                FontAttributes = FontAttributes.Bold,
                TextColor = unread > 0 ? navy : gold,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            }
        };

        var lastMessageLabel = new Label
        {
            Text = lastMessage,
            TextColor = unread > 0 ? gold : muted,
            FontSize = 13,
            FontFamily = BodyFont,
            MaxLines = 1,
            LineBreakMode = LineBreakMode.TailTruncation
        };

        var details = new VerticalStackLayout
        {
            Spacing = 4,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label
                {
                    Text = name,
                    TextColor = Colors.White,
                    FontSize = 15,
                    FontFamily = BodyFont,
                    FontAttributes = unread > 0 ? FontAttributes.Bold : FontAttributes.None,
                    LineBreakMode = LineBreakMode.TailTruncation
                },
                lastMessageLabel
            }
        };

        var timeLabel = new Label
        {
            Text = time,
            FontSize = 11,
            FontFamily = BodyFont,
            TextColor = unread > 0 ? gold : muted,
            HorizontalTextAlignment = TextAlignment.End
        };

        var tickLabel = new Label
        {
            FontSize = 11,
            FontFamily = BodyFont,
            FontAttributes = FontAttributes.Bold,
            HorizontalTextAlignment = TextAlignment.End
        };
        UpdateTickDisplay(tickLabel, isSent, isRead);

        var metaRow = new HorizontalStackLayout
        {
            Spacing = 4,
            HorizontalOptions = LayoutOptions.End,
            Children = { tickLabel, timeLabel }
        };

        var rightSide = new VerticalStackLayout
        {
            Spacing = 6,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Center,
            Children = { metaRow }
        };

        if (unread > 0)
        {
            rightSide.Children.Add(new Border
            {
                BackgroundColor = gold,
                Stroke = Colors.Transparent,
                StrokeShape = new RoundRectangle { CornerRadius = 11 },
                Padding = new Thickness(8, 2),
                HorizontalOptions = LayoutOptions.End,
                Content = new Label
                {
                    Text = unread > 99 ? "99+" : unread.ToString(),
                    FontSize = 11,
                    FontFamily = BodyFont,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = navy,
                    HorizontalTextAlignment = TextAlignment.Center
                }
            });
        }

        var rowGrid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 12
        };

        rowGrid.Add(avatar);
        Grid.SetColumn(avatar, 0);

        rowGrid.Add(details);
        Grid.SetColumn(details, 1);

        rowGrid.Add(rightSide);
        Grid.SetColumn(rightSide, 2);

        var card = new Border
        {
            BackgroundColor = unread > 0 ? elevatedCard : cardColor,
            Stroke = gold.WithAlpha(unread > 0 ? 0.38f : 0.14f),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Padding = new Thickness(12, 11),
            Content = rowGrid
        };

        var entry = new ChatEntryModel
        {
            Name = name,
            LastMessage = lastMessage,
            Time = time,
            Unread = unread,
            IsSent = isSent,
            IsRead = isRead,
            CardView = card,
            LastMessageLabel = lastMessageLabel,
            TimeLabel = timeLabel,
            TickLabel = tickLabel
        };

        entry.Thread.Add(new ConversationMessage
        {
            Sender = unread > 0 ? name : "You",
            Text = lastMessage,
            Time = time,
            IsOutgoing = unread == 0,
            IsSent = isSent || unread == 0,
            IsRead = isRead
        });

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (s, e) =>
        {
            entry.Unread = 0;
            card.BackgroundColor = cardColor;
            card.Stroke = gold.WithAlpha(0.14f);

            string threadPreview = string.Join(
                "\n",
                entry.Thread.TakeLast(5).Select(m =>
                {
                    string statusSuffix = m.IsOutgoing
                        ? $" [{FormatDeliveryTick(m.IsSent, m.IsRead)}]"
                        : string.Empty;
                    return $"{m.Sender} ({m.Time}): {m.Text}{statusSuffix}";
                }));

            string? reply = await DisplayPromptAsync(
                entry.Name,
                string.IsNullOrWhiteSpace(threadPreview)
                    ? "Send a message:"
                    : threadPreview + "\n\nSend a reply:",
                "Send",
                "Close",
                "Type a message...",
                maxLength: 300,
                keyboard: Keyboard.Text);

            if (!string.IsNullOrWhiteSpace(reply))
            {
                string cleanReply = reply.Trim();
                string nowLabel = DateTime.Now.ToString("HH:mm");

                entry.Thread.Add(new ConversationMessage
                {
                    Sender = "You",
                    Text = cleanReply,
                    Time = nowLabel,
                    IsOutgoing = true,
                    IsSent = true,
                    IsRead = false
                });

                entry.LastMessage = cleanReply;
                entry.Time = nowLabel;
                entry.IsSent = true;
                entry.IsRead = false;

                entry.LastMessageLabel.Text = cleanReply;
                entry.TimeLabel.Text = nowLabel;
                UpdateTickDisplay(entry.TickLabel, isSent: true, isRead: false);
            }
        };
        card.GestureRecognizers.Add(tap);

        chats.Add(entry);
        ApplyFilters();
    }
}
