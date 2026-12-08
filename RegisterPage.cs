
using Microsoft.Maui.Controls;

namespace MagungaHigh;

public class RegisterPage : ContentPage
{
    private readonly Entry nameEntry;
    private readonly Entry emailEntry;
    private readonly Entry passwordEntry;
    private readonly Entry confirmPasswordEntry;

    public RegisterPage()
    {
        Title = "Create Account";
        BackgroundColor = Color.FromArgb("#10182B");

        nameEntry = CreateEntry("Full name");
        
        emailEntry = CreateEntry("Email address");
        emailEntry.Keyboard = Keyboard.Email;

        passwordEntry = CreateEntry("Create password");
        passwordEntry.IsPassword = true;

        confirmPasswordEntry = CreateEntry("Confirm password");
        confirmPasswordEntry.IsPassword = true;

        var registerButton = new Button
        {
            Text = "CREATE ACCOUNT",
            BackgroundColor = Color.FromArgb("#D4AF37"),
            TextColor = Colors.Black,
            FontAttributes = FontAttributes.Bold,
            HeightRequest = 55,
            CornerRadius = 12
        };

        registerButton.Clicked += OnRegisterClicked;

        var loginButton = new Button
        {
            Text = "ALREADY HAVE AN ACCOUNT? LOGIN",
            BackgroundColor = Colors.Transparent,
            TextColor = Color.FromArgb("#D4AF37"),
            HeightRequest = 50
        };

        loginButton.Clicked += async (s, e) =>
        {
            await Navigation.PopAsync();
        };

        var layout = new VerticalStackLayout
        {
            Padding = new Thickness(25, 35),
            Spacing = 18,
            VerticalOptions = LayoutOptions.Center,

            Children =
            {
                new Label
                {
                    Text = "NATIONAL SCHOOL PORTAL",
                    FontSize = 23,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#D4AF37"),
                    HorizontalTextAlignment = TextAlignment.Center
                },

                new Label
                {
                    Text = "Create Your Account",
                    FontSize = 28,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Colors.White,
                    HorizontalTextAlignment = TextAlignment.Center
                },

                new Label
                {
                    Text = "Join the school community",
                    FontSize = 14,
                    TextColor = Colors.LightGray,
                    HorizontalTextAlignment = TextAlignment.Center
                },

                nameEntry,
                emailEntry,
                passwordEntry,
                confirmPasswordEntry,
                registerButton,
                loginButton
            }
        };

        Content = new Grid
        {
            Children =
            {
                new Image
                {
                    Source = "login-background.png",
                    Aspect = Aspect.AspectFill
                },

                new BoxView
                {
                    Color = Color.FromArgb("#10182B"),
                    Opacity = 0.70
                },

                new ScrollView
                {
                    Content = layout
                }
            }
        };
    }

    private Entry CreateEntry(string placeholder)
    {
        return new Entry
        {
            Placeholder = placeholder,
            PlaceholderColor = Colors.LightGray,
            TextColor = Colors.White,
            BackgroundColor = Color.FromArgb("#252A35"),
            HeightRequest = 55
        };
    }

    private async void OnRegisterClicked(object? sender, EventArgs e)
    {
        string name = nameEntry.Text?.Trim() ?? "";
        string email = emailEntry.Text?.Trim() ?? "";
        string password = passwordEntry.Text ?? "";
        string confirmPassword = confirmPasswordEntry.Text ?? "";

        if (string.IsNullOrWhiteSpace(name) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(confirmPassword))
        {
            await DisplayAlert(
                "Missing Information",
                "Please fill in all fields.",
                "OK");
            return;
        }

        if (!email.Contains("@") || !email.Contains("."))
        {
            await DisplayAlert(
                "Invalid Email",
                "Please enter a valid email address.",
                "OK");
            return;
        }

        if (password.Length < 8)
        {
            await DisplayAlert(
                "Weak Password",
                "Your password must contain at least 8 characters.",
                "OK");
            return;
        }

        if (password != confirmPassword)
        {
            await DisplayAlert(
                "Password Error",
                "Your passwords do not match.",
                "OK");
            return;
        }

        await DisplayAlert(
            "Registration",
            "Your information is valid. Account creation will be connected to the authentication service next.",
            "OK");
    }
}
