using Microsoft.Maui.Controls;

namespace MagungaHigh;

public class ProfilePage : ContentPage
{
    private readonly VerticalStackLayout postsList;
    private readonly Label nameLabel;
    private readonly Label nicknameLabel;
    private readonly Label emailLabel;
    private readonly Label streamLabel;
    private readonly Label roleLabel;
    private readonly Label statusLabel;
    private readonly Image profileImage;

    private string fullName = "Student Name";
    private string nickname = "Nickname";
    private string email = "student@example.com";
    private string stream = "Victors";
    private string role = "Member";
    private string status = "Approved";

    private readonly List<UserPost> userPosts = new();

    private readonly Color navy = Color.FromArgb("#101820");
    private readonly Color gold = Color.FromArgb("#D4AF37");
    private readonly Color muted = Color.FromArgb("#AAB2BD");

    public ProfilePage()
    {
        Title = "Profile";
        BackgroundColor = navy;

        profileImage = new Image
        {
            Source = "dotnet_bot.png",
            HeightRequest = 100,
            WidthRequest = 100,
            Aspect = Aspect.AspectFill
        };

        var photoFrame = new Border
        {
            Stroke = gold,
            StrokeThickness = 2,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle
            {
                CornerRadius = 50
            },
            HeightRequest = 104,
            WidthRequest = 104,
            Content = profileImage,
            HorizontalOptions = LayoutOptions.Center
        };

        nameLabel = CreateLabel(fullName, 23, Colors.White, true);
        nicknameLabel = CreateLabel("@" + nickname, 14, gold);
        emailLabel = CreateLabel(email, 13, muted);
        streamLabel = CreateLabel("Stream: " + stream, 13, Colors.White);
        roleLabel = CreateLabel("Role: " + role, 13, Colors.White);
        statusLabel = CreateLabel("Status: " + status, 13, gold);

        var editButton = CreateButton("Edit Profile", EditProfile);
        var photoButton = CreateButton("Change Photo", ChangePhoto);

        var profileActions = new HorizontalStackLayout
        {
            Spacing = 10,
            HorizontalOptions = LayoutOptions.Center
        };

        profileActions.Add(editButton);
        profileActions.Add(photoButton);

        postsList = new VerticalStackLayout
        {
            Spacing = 0
        };

        var postsHeading = CreateLabel("My Posts", 19, Colors.White, true);

        var content = new VerticalStackLayout
        {
            Padding = new Thickness(18, 20),
            Spacing = 12
        };

        content.Add(photoFrame);
        content.Add(nameLabel);
        content.Add(nicknameLabel);
        content.Add(emailLabel);
        content.Add(streamLabel);
        content.Add(roleLabel);
        content.Add(statusLabel);
        content.Add(profileActions);

        content.Add(new BoxView
        {
            HeightRequest = 1,
            Color = Color.FromArgb("#34404A"),
            Margin = new Thickness(0, 10)
        });

        content.Add(postsHeading);
        content.Add(postsList);

        Content = new ScrollView
        {
            Content = content
        };

        // Temporary sample posts
        AddPost("Welcome to my profile!");
        AddPost("My first post on the school community.");
    }

    private Label CreateLabel(
        string text,
        double size,
        Color color,
        bool bold = false)
    {
        return new Label
        {
            Text = text,
            FontSize = size,
            TextColor = color,
            FontAttributes = bold
                ? FontAttributes.Bold
                : FontAttributes.None,
            HorizontalTextAlignment = TextAlignment.Center
        };
    }

    private Button CreateButton(
        string text,
        EventHandler action)
    {
        var button = new Button
        {
            Text = text,
            TextColor = gold,
            BackgroundColor = Color.FromArgb("#252A35"),
            BorderColor = gold,
            BorderWidth = 1,
            CornerRadius = 10,
            FontSize = 12,
            Padding = new Thickness(12, 8)
        };

        button.Clicked += action;
        return button;
    }

    private async void EditProfile(object? sender, EventArgs e)
    {
        string? newName = await DisplayPromptAsync(
            "Edit Profile",
            "Enter your full name:",
            initialValue: fullName);

        if (newName == null)
            return;

        string? newNickname = await DisplayPromptAsync(
            "Edit Profile",
            "Enter your nickname:",
            initialValue: nickname);

        if (newNickname == null)
            return;

        fullName = newName.Trim();
        nickname = newNickname.Trim();

        nameLabel.Text = fullName;
        nicknameLabel.Text = "@" + nickname;
    }

    private async void ChangePhoto(object? sender, EventArgs e)
    {
        try
        {
            var result = await FilePicker.Default.PickAsync(
                new PickOptions
                {
                    PickerTitle = "Choose a profile photo",
                    FileTypes = FilePickerFileType.Images
                });

            if (result == null)
                return;

            profileImage.Source = ImageSource.FromFile(result.FullPath);

            await DisplayAlert(
                "Photo selected",
                "The new photo is displayed locally. Permanent upload will be connected later.",
                "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    public void AddPost(string text)
    {
        userPosts.Insert(0, new UserPost
        {
            Text = text,
            Time = DateTime.Now
        });

        RefreshPosts();
    }

    private void RefreshPosts()
    {
        postsList.Clear();

        if (userPosts.Count == 0)
        {
            postsList.Add(CreateLabel(
                "You haven't made any posts yet.",
                14,
                muted));

            return;
        }

        foreach (var post in userPosts.OrderByDescending(p => p.Time))
        {
            postsList.Add(BuildPost(post));
        }
    }

    private View BuildPost(UserPost post)
    {
        var postText = new Label
        {
            Text = post.Text,
            TextColor = Colors.White,
            FontSize = 15
        };

        var postTime = new Label
        {
            Text = post.Time.ToString("dd MMM yyyy, hh:mm tt"),
            TextColor = muted,
            FontSize = 11
        };

        var editButton = new Button
        {
            Text = "Edit",
            TextColor = gold,
            BackgroundColor = Colors.Transparent,
            FontSize = 12
        };

        editButton.Clicked += async (s, e) =>
        {
            string? edited = await DisplayPromptAsync(
                "Edit Post",
                "Update your post:",
                initialValue: post.Text);

            if (edited == null)
                return;

            post.Text = edited;
            RefreshPosts();
        };

        var deleteButton = new Button
        {
            Text = "Delete",
            TextColor = Color.FromArgb("#FF7777"),
            BackgroundColor = Colors.Transparent,
            FontSize = 12
        };

        deleteButton.Clicked += async (s, e) =>
        {
            bool confirm = await DisplayAlert(
                "Delete Post",
                "Are you sure you want to delete this post?",
                "Delete",
                "Cancel");

            if (confirm)
            {
                userPosts.Remove(post);
                RefreshPosts();
            }
        };

        var actions = new HorizontalStackLayout
        {
            Spacing = 8
        };

        actions.Add(editButton);
        actions.Add(deleteButton);

        return new VerticalStackLayout
        {
            Padding = new Thickness(5, 15),
            Spacing = 7,
            Children =
            {
                postText,
                postTime,
                actions,
                new BoxView
                {
                    HeightRequest = 1,
                    Color = Color.FromArgb("#34404A")
                }
            }
        };
    }

    private class UserPost
    {
        public string Text { get; set; } = "";
        public DateTime Time { get; set; }
    }
}
