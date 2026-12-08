using Microsoft.Maui.Controls;
using Microsoft.Maui.Media;

namespace MagungaHigh;

public class RegisterPage : ContentPage
{
    private readonly Label logoLabel;
    private readonly Entry realNameEntry;
    private readonly Entry usernameEntry;
    private readonly Entry nicknameEntry;
    private readonly Entry emailEntry;
    private readonly Entry phoneEntry;
    private readonly Entry passwordEntry;
    private readonly Entry confirmPasswordEntry;
    private readonly DatePicker dateOfBirthPicker;

    private readonly Image profilePreview;
    private readonly Image coverPreview;

    private FileResult? profilePhoto;
    private FileResult? coverPhoto;

    private bool isAnimating;

    private int glowIndex;

    private readonly Color[] glowColors =
    {
        Color.FromArgb("#D4AF37"),
        Color.FromArgb("#00D9FF"),
        Color.FromArgb("#A855F7"),
        Color.FromArgb("#00FF99"),
        Color.FromArgb("#FF4D8D")
    };

    public RegisterPage()
    {
        Title = "Create Account";
        BackgroundColor = Color.FromArgb("#080F20");

        logoLabel = new Label
        {
            Text = "ZENOVA",
            FontSize = 36,
            FontAttributes = FontAttributes.Bold,
            TextColor = glowColors[0],
            CharacterSpacing = 5,
            HorizontalTextAlignment = TextAlignment.Center
        };

        ApplyGlow(glowColors[0]);

        realNameEntry = CreateEntry("Your real name");
        usernameEntry = CreateEntry("Choose a username");
        nicknameEntry = CreateEntry("Choose your nickname");
        emailEntry = CreateEntry("Email address");
        phoneEntry = CreateEntry("Phone number");
        passwordEntry = CreateEntry("Create password", true);
        confirmPasswordEntry = CreateEntry("Confirm password", true);

        emailEntry.Keyboard = Keyboard.Email;
        phoneEntry.Keyboard = Keyboard.Telephone;

        dateOfBirthPicker = new DatePicker
        {
            MaximumDate = DateTime.Today,
            Date = new DateTime(2000, 1, 1),
            TextColor = Colors.White,
            BackgroundColor = Color.FromArgb("#202B40"),
            HeightRequest = 55
        };

        profilePreview = CreatePhotoPreview();
        coverPreview = CreatePhotoPreview();

        var profileButton = CreatePhotoButton(
            "Choose Profile Picture",
            PickProfilePhotoAsync);

        var coverButton = CreatePhotoButton(
            "Choose Cover Photo",
            PickCoverPhotoAsync);

        var registerButton = new Button
        {
            Text = "CREATE ZENOVA ACCOUNT",
            BackgroundColor = Color.FromArgb("#D4AF37"),
            TextColor = Colors.Black,
            FontAttributes = FontAttributes.Bold,
            FontSize = 16,
            HeightRequest = 55,
            CornerRadius = 14
        };

        registerButton.Clicked += RegisterButton_Clicked;

        var backButton = new Button
        {
            Text = "Already have an account? Login",
            BackgroundColor = Colors.Transparent,
            TextColor = Color.FromArgb("#D4AF37")
        };

        backButton.Clicked += async (s, e) =>
        {
            await Navigation.PopAsync();
        };

        var layout = new VerticalStackLayout
        {
            Padding = new Thickness(22, 35, 22, 40),
            Spacing = 15,
            Children =
            {
                logoLabel,

                new Label
                {
                    Text = "CREATE YOUR ACCOUNT",
                    TextColor = Colors.White,
                    FontSize = 21,
                    FontAttributes = FontAttributes.Bold,
                    HorizontalTextAlignment = TextAlignment.Center
                },

                new Label
                {
                    Text = "Join ZENOVA. Connect, learn and grow.",
                    TextColor = Color.FromArgb("#B8C2D6"),
                    FontSize = 14,
                    HorizontalTextAlignment = TextAlignment.Center
                },

                SectionTitle("PERSONAL INFORMATION"),
                realNameEntry,
                usernameEntry,
                nicknameEntry,

                new Label
                {
                    Text = "Your nickname is the name other members will see.",
                    TextColor = Color.FromArgb("#D4AF37"),
                    FontSize = 12
                },

                new Label
                {
                    Text = "Date of birth",
                    TextColor = Colors.White,
                    FontAttributes = FontAttributes.Bold
                },

                dateOfBirthPicker,

                SectionTitle("ACCOUNT INFORMATION"),
                emailEntry,
                phoneEntry,

                new Label
                {
                    Text = "Your phone number and email will remain private.",
                    TextColor = Color.FromArgb("#B8C2D6"),
                    FontSize = 12
                },

                passwordEntry,
                confirmPasswordEntry,

                SectionTitle("YOUR PHOTOS"),

                new Label
                {
                    Text = "Profile picture",
                    TextColor = Colors.White,
                    FontAttributes = FontAttributes.Bold
                },

                profilePreview,
                profileButton,

                new Label
                {
                    Text = "Cover photo",
                    TextColor = Colors.White,
                    FontAttributes = FontAttributes.Bold
                },

                coverPreview,
                coverButton,

                new Label
                {
                    Text = "Your photos will appear on your public profile.",
                    TextColor = Color.FromArgb("#B8C2D6"),
                    FontSize = 12
                },

                registerButton,
                backButton
            }
        };

        layout.GestureRecognizers.Add(
            new TapGestureRecognizer
            {
                Command = new Command(async () =>
                {
                    await ChangeGlowAsync();
                })
            });

        Content = new ScrollView
        {
            Content = layout
        };

        realNameEntry.Focused += OnInputFocused;
        usernameEntry.Focused += OnInputFocused;
        nicknameEntry.Focused += OnInputFocused;
        emailEntry.Focused += OnInputFocused;
        phoneEntry.Focused += OnInputFocused;
        passwordEntry.Focused += OnInputFocused;
        confirmPasswordEntry.Focused += OnInputFocused;
    }

    private Entry CreateEntry(string placeholder, bool password = false)
    {
        return new Entry
        {
            Placeholder = placeholder,
            PlaceholderColor = Colors.LightGray,
            TextColor = Colors.White,
            IsPassword = password,
            BackgroundColor = Color.FromArgb("#202B40"),
            HeightRequest = 55
        };
    }

    private Image CreatePhotoPreview()
    {
        return new Image
        {
            Source = null,
            HeightRequest = 150,
            Aspect = Aspect.AspectFill,
            BackgroundColor = Color.FromArgb("#202B40")
        };
    }

    private Button CreatePhotoButton(string text, Func<Task> action)
    {
        var button = new Button
        {
            Text = text,
            BackgroundColor = Color.FromArgb("#26344D"),
            TextColor = Color.FromArgb("#D4AF37"),
            CornerRadius = 10
        };

        button.Clicked += async (s, e) =>
        {
            await action();
        };

        return button;
    }

    private Label SectionTitle(string text)
    {
        return new Label
        {
            Text = text,
            TextColor = Color.FromArgb("#D4AF37"),
            FontAttributes = FontAttributes.Bold,
            FontSize = 14,
            Margin = new Thickness(0, 12, 0, 2)
        };
    }

    private void ApplyGlow(Color color)
    {
        logoLabel.TextColor = color;

        logoLabel.Shadow = new Shadow
        {
            Brush = new SolidColorBrush(color),
            Offset = new Point(0, 0),
            Radius = 25,
            Opacity = 1
        };
    }

    private async void OnInputFocused(object? sender, FocusEventArgs e)
    {
        await ChangeGlowAsync();
    }

    private async Task ChangeGlowAsync()
    {
        if (isAnimating)
            return;

        isAnimating = true;

        try
        {
            glowIndex = (glowIndex + 1) % glowColors.Length;

            await logoLabel.ScaleTo(1.08, 130);

            ApplyGlow(glowColors[glowIndex]);

            await logoLabel.ScaleTo(1.0, 180);
        }
        finally
        {
            isAnimating = false;
        }
    }

    private async Task PickProfilePhotoAsync()
    {
        try
        {
            profilePhoto = await MediaPicker.Default.PickPhotoAsync();

            if (profilePhoto != null)
            {
                profilePreview.Source =
                    ImageSource.FromFile(profilePhoto.FullPath);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Photo selection",
                ex.Message,
                "OK");
        }
    }

    private async Task PickCoverPhotoAsync()
    {
        try
        {
            coverPhoto = await MediaPicker.Default.PickPhotoAsync();

            if (coverPhoto != null)
            {
                coverPreview.Source =
                    ImageSource.FromFile(coverPhoto.FullPath);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Photo selection",
                ex.Message,
                "OK");
        }
    }

    private async void RegisterButton_Clicked(
        object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(realNameEntry.Text) ||
            string.IsNullOrWhiteSpace(usernameEntry.Text) ||
            string.IsNullOrWhiteSpace(nicknameEntry.Text) ||
            string.IsNullOrWhiteSpace(emailEntry.Text) ||
            string.IsNullOrWhiteSpace(phoneEntry.Text) ||
            string.IsNullOrWhiteSpace(passwordEntry.Text) ||
            string.IsNullOrWhiteSpace(confirmPasswordEntry.Text))
        {
            await DisplayAlert(
                "Missing information",
                "Please complete all the fields.",
                "OK");

            return;
        }

        if (passwordEntry.Text != confirmPasswordEntry.Text)
        {
            await DisplayAlert(
                "Password mismatch",
                "Your passwords do not match.",
                "OK");

            return;
        }

        if (passwordEntry.Text!.Length < 6)
        {
            await DisplayAlert(
                "Weak password",
                "Your password must contain at least 6 characters.",
                "OK");

            return;
        }

        if (profilePhoto == null || coverPhoto == null)
        {
            await DisplayAlert(
                "Photos required",
                "Please choose both a profile picture and a cover photo.",
                "OK");

            return;
        }

        await DisplayAlert(
            "Registration details ready",
            "Your information has been collected. Secure account creation and profile photo uploading will be connected in the next step.",
            "OK");
    }
}
