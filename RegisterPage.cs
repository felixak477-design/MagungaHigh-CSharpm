using Microsoft.Maui.Controls;
using Microsoft.Maui.Media;

namespace MagungaHigh;

public class RegisterPage : ContentPage
{
    private readonly FirebaseAuthService authService = new();
    private readonly CloudinaryUploadService uploadService = new();

    private Entry realNameEntry = null!;
    private Entry usernameEntry = null!;
    private Entry nicknameEntry = null!;
    private Entry emailEntry = null!;
    private Entry phoneEntry = null!;
    private Entry passwordEntry = null!;
    private Entry confirmPasswordEntry = null!;
    private Entry institutionEntry = null!;

    private Picker institutionTypePicker = null!;
    private DatePicker dateOfBirthPicker = null!;

    private Image profilePreview = null!;
    private Image coverPreview = null!;

    private Label statusLabel = null!;
    private Button registerButton = null!;

    private FileResult? profilePhoto;
    private FileResult? coverPhoto;

    private bool isRegistering;

    private readonly Color backgroundColor =
        Color.FromArgb("#10182B");

    private readonly Color goldColor =
        Color.FromArgb("#D4AF37");

    private readonly Color fieldColor =
        Color.FromArgb("#202A40");

    public RegisterPage()
    {
        Title = "Create Account";
        BackgroundColor = backgroundColor;

        BuildPage();
    }

    private void BuildPage()
    {
        realNameEntry = CreateEntry("Full real name");
        usernameEntry = CreateEntry("Username");
        nicknameEntry = CreateEntry("Public nickname");
        emailEntry = CreateEntry("Email address");
        emailEntry.Keyboard = Keyboard.Email;

        phoneEntry = CreateEntry("Phone number");
        phoneEntry.Keyboard = Keyboard.Telephone;

        passwordEntry = CreateEntry("Password");
        passwordEntry.IsPassword = true;

        confirmPasswordEntry = CreateEntry("Confirm password");
        confirmPasswordEntry.IsPassword = true;

        institutionEntry = CreateEntry("Institution name");

        institutionTypePicker = new Picker
        {
            Title = "Select institution type",
            TextColor = Colors.White,
            BackgroundColor = fieldColor,
            ItemsSource = new List<string>
            {
                "Primary School",
                "Secondary School",
                "College",
                "University",
                "Technical Institution",
                "Vocational Training Centre",
                "Training Centre",
                "Workplace or Company",
                "Religious Institution",
                "Other Institution"
            }
        };

        dateOfBirthPicker = new DatePicker
        {
            MaximumDate = DateTime.Today,
            Date = DateTime.Today.AddYears(-18),
            TextColor = Colors.White
        };

        profilePreview = CreatePreview();
        coverPreview = CreatePreview();

        statusLabel = new Label
        {
            Text = "",
            TextColor = goldColor,
            FontSize = 13,
            HorizontalTextAlignment = TextAlignment.Center
        };

        var profileButton = CreateButton(
            "Choose Profile Picture",
            ChooseProfilePhotoAsync);

        var coverButton = CreateButton(
            "Choose Cover Photo",
            ChooseCoverPhotoAsync);

        registerButton = new Button
        {
            Text = "CREATE ACCOUNT",
            BackgroundColor = goldColor,
            TextColor = Colors.Black,
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 12,
            HeightRequest = 52
        };

        registerButton.Clicked +=
            async (s, e) => await RegisterAsync();

        var content = new VerticalStackLayout
        {
            Padding = new Thickness(22, 20),
            Spacing = 14
        };

        content.Children.Add(new Label
        {
            Text = "JOIN ZENOVA",
            FontSize = 27,
            FontAttributes = FontAttributes.Bold,
            TextColor = goldColor,
            HorizontalTextAlignment = TextAlignment.Center
        });

        content.Children.Add(new Label
        {
            Text = "Create your account and connect with people from different institutions.",
            FontSize = 14,
            TextColor = Colors.White,
            HorizontalTextAlignment = TextAlignment.Center
        });

        AddSection(content, "PERSONAL DETAILS");

        AddField(content, "Real name", realNameEntry);
        AddField(content, "Username", usernameEntry);
        AddField(content, "Public nickname", nicknameEntry);
        AddField(content, "Email", emailEntry);
        AddField(content, "Phone number", phoneEntry);
        AddField(content, "Date of birth", dateOfBirthPicker);
        AddField(content, "Password", passwordEntry);
        AddField(content, "Confirm password", confirmPasswordEntry);

        AddSection(content, "INSTITUTION");

        AddField(content, "Institution name", institutionEntry);
        AddField(content, "Institution type", institutionTypePicker);

        AddSection(content, "PROFILE PHOTOS");

        content.Children.Add(new Label
        {
            Text = "Profile picture",
            TextColor = Colors.White
        });

        content.Children.Add(profilePreview);
        content.Children.Add(profileButton);

        content.Children.Add(new Label
        {
            Text = "Cover photo",
            TextColor = Colors.White
        });

        content.Children.Add(coverPreview);
        content.Children.Add(coverButton);

        content.Children.Add(new Label
        {
            Text = "Your public profile displays your nickname, institution and selected photos. Your real name, phone number and date of birth remain private.",
            FontSize = 12,
            TextColor = Colors.LightGray
        });

        content.Children.Add(statusLabel);
        content.Children.Add(registerButton);

        content.Children.Add(new Label
        {
            Text = "By creating an account, you agree to use ZENOVA responsibly.",
            FontSize = 11,
            TextColor = Colors.LightGray,
            HorizontalTextAlignment = TextAlignment.Center
        });

        Content = new ScrollView
        {
            Content = content
        };
    }

    private Entry CreateEntry(string placeholder)
    {
        return new Entry
        {
            Placeholder = placeholder,
            PlaceholderColor = Colors.LightGray,
            TextColor = Colors.White,
            BackgroundColor = fieldColor,
            HeightRequest = 48
        };
    }

    private Image CreatePreview()
    {
        return new Image
        {
            HeightRequest = 150,
            Aspect = Aspect.AspectFill,
            BackgroundColor = fieldColor
        };
    }

    private Button CreateButton(
        string title,
        Func<Task> action)
    {
        var button = new Button
        {
            Text = title,
            BackgroundColor = fieldColor,
            TextColor = goldColor,
            CornerRadius = 10
        };

        button.Clicked += async (s, e) =>
            await action();

        return button;
    }

    private void AddSection(
        VerticalStackLayout layout,
        string title)
    {
        layout.Children.Add(new Label
        {
            Text = title,
            FontSize = 15,
            FontAttributes = FontAttributes.Bold,
            TextColor = goldColor,
            Margin = new Thickness(0, 12, 0, 0)
        });
    }

    private void AddField(
        VerticalStackLayout layout,
        string title,
        View control)
    {
        layout.Children.Add(new Label
        {
            Text = title,
            TextColor = Colors.LightGray,
            FontSize = 12
        });

        layout.Children.Add(control);
    }

    private async Task ChooseProfilePhotoAsync()
    {
        try
        {
            var photo =
                await MediaPicker.Default.PickPhotoAsync();

            if (photo == null)
                return;

            profilePhoto = photo;

            profilePreview.Source =
                ImageSource.FromFile(photo.FullPath);
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Photo selection",
                ex.Message,
                "OK");
        }
    }

    private async Task ChooseCoverPhotoAsync()
    {
        try
        {
            var photo =
                await MediaPicker.Default.PickPhotoAsync();

            if (photo == null)
                return;

            coverPhoto = photo;

            coverPreview.Source =
                ImageSource.FromFile(photo.FullPath);
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Photo selection",
                ex.Message,
                "OK");
        }
    }

    private async Task RegisterAsync()
    {
        if (isRegistering)
            return;

        string realName =
            realNameEntry.Text?.Trim() ?? "";

        string username =
            usernameEntry.Text?.Trim().ToLowerInvariant() ?? "";

        string nickname =
            nicknameEntry.Text?.Trim() ?? "";

        string email =
            emailEntry.Text?.Trim() ?? "";

        string phone =
            phoneEntry.Text?.Trim() ?? "";

        string password =
            passwordEntry.Text ?? "";

        string confirmPassword =
            confirmPasswordEntry.Text ?? "";

        string institution =
            institutionEntry.Text?.Trim() ?? "";

        // FIX: Handle the nullable date safely.
        DateTime dateOfBirth =
            dateOfBirthPicker.Date ?? DateTime.Today;

        if (string.IsNullOrWhiteSpace(realName) ||
            string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(nickname) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(phone) ||
            string.IsNullOrWhiteSpace(institution))
        {
            await DisplayAlert(
                "Missing details",
                "Please complete all personal and institution fields.",
                "OK");

            return;
        }

        if (institutionTypePicker.SelectedItem == null)
        {
            await DisplayAlert(
                "Institution type",
                "Please select your institution type.",
                "OK");

            return;
        }

        if (dateOfBirth >= DateTime.Today)
        {
            await DisplayAlert(
                "Date of birth",
                "Please enter a valid date of birth.",
                "OK");

            return;
        }

        if (username.Length < 3 ||
            username.Length > 30)
        {
            await DisplayAlert(
                "Username",
                "Your username must contain between 3 and 30 characters.",
                "OK");

            return;
        }

        if (password.Length < 6)
        {
            await DisplayAlert(
                "Password",
                "Your password must contain at least 6 characters.",
                "OK");

            return;
        }

        if (password != confirmPassword)
        {
            await DisplayAlert(
                "Password",
                "The passwords do not match.",
                "OK");

            return;
        }

        if (profilePhoto == null ||
            coverPhoto == null)
        {
            await DisplayAlert(
                "Photos required",
                "Please choose both a profile picture and a cover photo.",
                "OK");

            return;
        }

        isRegistering = true;
        registerButton.IsEnabled = false;

        try
        {
            registerButton.Text = "UPLOADING PHOTOS...";

            statusLabel.Text =
                "Uploading profile picture...";

            string profileUrl =
                await uploadService.UploadProfilePhotoAsync(
                    profilePhoto);

            statusLabel.Text =
                "Uploading cover photo...";

            string coverUrl =
                await uploadService.UploadCoverPhotoAsync(
                    coverPhoto);

            statusLabel.Text =
                "Creating your ZENOVA account...";

            registerButton.Text =
                "CREATING ACCOUNT...";

            string institutionType =
                institutionTypePicker.SelectedItem.ToString()!;

            await authService.RegisterMemberAsync(
                realName,
                username,
                nickname,
                email,
                phone,
                dateOfBirth,
                institution,
                institutionType,
                profileUrl,
                coverUrl,
                password);

            statusLabel.Text =
                "Account created successfully.";

            await DisplayAlert(
                "Welcome to ZENOVA",
                "Your account has been created. Check your email and verify your email address before logging in.",
                "OK");

            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            statusLabel.Text =
                "Registration failed.";

            await DisplayAlert(
                "Registration error",
                ex.Message,
                "OK");
        }
        finally
        {
            isRegistering = false;
            registerButton.IsEnabled = true;
            registerButton.Text = "CREATE ACCOUNT";
        }
    }
}
