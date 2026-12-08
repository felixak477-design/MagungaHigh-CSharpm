using Microsoft.Maui.Controls;

namespace MagungaHigh;

public class CommunityPage : ContentPage
{
    private readonly Color navy = Color.FromArgb("#101820");
    private readonly Color gold = Color.FromArgb("#D4AF37");
    private readonly Color muted = Color.FromArgb("#AAB3C2");

    private readonly VerticalStackLayout feed;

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

        // Temporary sample posts
        feed.Children.Add(BuildPost(
            "Felix Lamic",
            "Victors",
            "Welcome to our national school community! Let's share knowledge, ideas and learning materials.",
            "2 minutes ago",
            "0 likes",
            "0 comments"
        ));

        feed.Children.Add(BuildPost(
            "School Community",
            "National",
            "Students can now use this platform to share educational resources and communicate with others.",
            "Today",
            "0 likes",
            "0 comments"
        ));

        Content = new ScrollView
        {
            Content = feed
        };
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

    private View BuildPost(
        string author,
        string stream,
        string message,
        string time,
        string likes,
        string comments)
    {
        bool liked = false;
        int likeCount = 0;

        var avatar = new Label
        {
            Text = author.Length > 0
                ? author.Substring(0, 1).ToUpper()
                : "?",
            FontSize = 20,
            FontAttributes = FontAttributes.Bold,
            TextColor = navy,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
            BackgroundColor = gold,
            WidthRequest = 44,
            HeightRequest = 44
        };

        var authorDetails = new VerticalStackLayout
        {
            Spacing = 3,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label
                {
                    Text = author,
                    TextColor = Colors.White,
                    FontSize = 15,
                    FontAttributes = FontAttributes.Bold
                },

                new Label
                {
                    Text = stream + " · " + time,
                    TextColor = muted,
                    FontSize = 11
                }
            }
        };

        var header = new HorizontalStackLayout
        {
            Spacing = 11,
            Children =
            {
                avatar,
                authorDetails
            }
        };

        var messageLabel = new Label
        {
            Text = message,
            FontSize = 14,
            TextColor = Colors.White,
            LineHeight = 1.35,
            Margin = new Thickness(0, 15, 0, 15)
        };

        var likeLabel = new Label
        {
            Text = likes,
            TextColor = muted,
            FontSize = 12
        };

        var commentLabel = new Label
        {
            Text = comments,
            TextColor = muted,
            FontSize = 12
        };

        var likeButton = new Button
        {
            Text = "♡ Like",
            BackgroundColor = Colors.Transparent,
            TextColor = gold,
            FontSize = 13,
            Padding = new Thickness(5)
        };

        likeButton.Clicked += (s, e) =>
        {
            liked = !liked;

            likeCount += liked ? 1 : -1;

            likeButton.Text = liked ? "♥ Liked" : "♡ Like";

            likeButton.TextColor = liked
                ? Color.FromArgb("#FF647C")
                : gold;

            likeLabel.Text = (int.Parse(
                likes.Split(' ')[0]) + likeCount) + " likes";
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
                "The comment system will be connected to the database.",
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

        var post = new VerticalStackLayout
        {
            Spacing = 5,
            Padding = new Thickness(0, 15, 0, 15),
            Children =
            {
                header,
                messageLabel,
                new HorizontalStackLayout
                {
                    Spacing = 15,
                    Children =
                    {
                        likeLabel,
                        commentLabel
                    }
                },
                actions
            }
        };

        // Subtle separator, not a card border.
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
                post,
                separator
            }
        };
    }
}
