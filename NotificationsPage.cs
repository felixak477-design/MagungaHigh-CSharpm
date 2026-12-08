using Microsoft.Maui.Controls;

namespace MagungaHigh;

public class NotificationsPage : ContentPage
{
    private readonly VerticalStackLayout notificationList;
    private readonly Label unreadCountLabel;

    private readonly List<NotificationItem> notifications = new();

    private readonly Color navy = Color.FromArgb("#101820");
    private readonly Color gold = Color.FromArgb("#D4AF37");
    private readonly Color muted = Color.FromArgb("#AAB2BD");
    private readonly Color white = Colors.White;

    public NotificationsPage()
    {
        Title = "Notifications";
        BackgroundColor = navy;

        notificationList = new VerticalStackLayout
        {
            Spacing = 0
        };

        unreadCountLabel = new Label
        {
            TextColor = gold,
            FontSize = 13,
            VerticalOptions = LayoutOptions.Center
        };

        var heading = new Label
        {
            Text = "Notifications",
            TextColor = white,
            FontSize = 25,
            FontAttributes = FontAttributes.Bold,
            VerticalOptions = LayoutOptions.Center
        };

        var markAllButton = new Button
        {
            Text = "Mark all read",
            TextColor = gold,
            BackgroundColor = Colors.Transparent,
            FontSize = 12,
            Padding = new Thickness(5, 8),
            HorizontalOptions = LayoutOptions.End
        };

        markAllButton.Clicked += MarkAllAsRead;

        var topRow = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };

        topRow.Add(heading, 0, 0);
        topRow.Add(markAllButton, 1, 0);

        var content = new VerticalStackLayout
        {
            Padding = new Thickness(18, 15),
            Spacing = 15
        };

        content.Add(topRow);
        content.Add(unreadCountLabel);
        content.Add(new BoxView
        {
            HeightRequest = 1,
            Color = Color.FromArgb("#34404A")
        });
        content.Add(notificationList);

        Content = new ScrollView
        {
            Content = content
        };

        // Temporary sample notifications
        AddNotification(
            "Welcome",
            "Welcome to the school community.",
            DateTime.Now);

        AddNotification(
            "Learning Centre",
            "Your learning materials are ready.",
            DateTime.Now.AddMinutes(-10));

        AddNotification(
            "Account",
            "Your account has been created successfully.",
            DateTime.Now.AddMinutes(-30));

        RefreshNotifications();
    }

    public void AddNotification(
        string title,
        string message,
        DateTime? time = null)
    {
        notifications.Add(new NotificationItem
        {
            Title = title,
            Message = message,
            Time = time ?? DateTime.Now,
            IsRead = false
        });

        RefreshNotifications();
    }

    private void RefreshNotifications()
    {
        notificationList.Clear();

        var sortedNotifications = notifications
            .OrderByDescending(n => n.Time)
            .ToList();

        int unread = notifications.Count(n => !n.IsRead);

        unreadCountLabel.Text = unread == 1
            ? "1 unread notification"
            : $"{unread} unread notifications";

        if (sortedNotifications.Count == 0)
        {
            notificationList.Add(new Label
            {
                Text = "You have no notifications yet.",
                TextColor = muted,
                FontSize = 15,
                HorizontalTextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 40)
            });

            return;
        }

        foreach (var notification in sortedNotifications)
        {
            notificationList.Add(BuildNotification(notification));
        }
    }

    private View BuildNotification(NotificationItem notification)
    {
        var title = new Label
        {
            Text = notification.Title,
            TextColor = notification.IsRead ? muted : white,
            FontSize = 16,
            FontAttributes = FontAttributes.Bold
        };

        var message = new Label
        {
            Text = notification.Message,
            TextColor = muted,
            FontSize = 13
        };

        var time = new Label
        {
            Text = notification.Time.ToString("dd MMM, hh:mm tt"),
            TextColor = muted,
            FontSize = 11
        };

        var status = new Label
        {
            Text = notification.IsRead ? "Read" : "New",
            TextColor = notification.IsRead ? muted : gold,
            FontSize = 11
        };

        var markReadButton = new Button
        {
            Text = notification.IsRead ? "Read" : "Mark read",
            TextColor = gold,
            BackgroundColor = Colors.Transparent,
            FontSize = 11,
            Padding = new Thickness(5, 5)
        };

        markReadButton.Clicked += (sender, args) =>
        {
            notification.IsRead = true;
            RefreshNotifications();
        };

        var deleteButton = new Button
        {
            Text = "Delete",
            TextColor = Color.FromArgb("#FF7777"),
            BackgroundColor = Colors.Transparent,
            FontSize = 11,
            Padding = new Thickness(5, 5)
        };

        deleteButton.Clicked += (sender, args) =>
        {
            notifications.Remove(notification);
            RefreshNotifications();
        };

        var actionRow = new HorizontalStackLayout
        {
            Spacing = 8,
            HorizontalOptions = LayoutOptions.End
        };

        actionRow.Add(status);
        actionRow.Add(markReadButton);
        actionRow.Add(deleteButton);

        var details = new VerticalStackLayout
        {
            Spacing = 5
        };

        details.Add(title);
        details.Add(message);
        details.Add(time);
        details.Add(actionRow);

        var row = new Grid
        {
            Padding = new Thickness(5, 14),
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star)
            }
        };

        row.Add(details, 0, 0);

        var separator = new BoxView
        {
            HeightRequest = 1,
            Color = Color.FromArgb("#34404A")
        };

        return new VerticalStackLayout
        {
            Spacing = 0,
            Children =
            {
                row,
                separator
            }
        };
    }

    private void MarkAllAsRead(object? sender, EventArgs e)
    {
        foreach (var notification in notifications)
        {
            notification.IsRead = true;
        }

        RefreshNotifications();
    }

    private class NotificationItem
    {
        public string Title { get; set; } = "";
        public string Message { get; set; } = "";
        public DateTime Time { get; set; }
        public bool IsRead { get; set; }
    }
}
