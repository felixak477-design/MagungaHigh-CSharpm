
using Microsoft.Maui.Controls;

namespace MagungaHigh;

public class LoginPage : ContentPage
{
    private readonly Entry emailEntry;
    private readonly Entry passwordEntry;

    public LoginPage()
    {
        Title = "Login";
        BackgroundColor = Color.FromArgb("#10182B");

        emailEntry = new Entry
        {
            Placeholder = "Email address",
            PlaceholderColor = Colors.LightGray,
            TextColor = Colors.White,
            Keyboard = Keyboard.Email,
            BackgroundColor = Color.FromArgb("#252A35"),
            HeightRequest = 55
        };

        passwordEntry = new Entry
        {
            Placeholder = "Password",
            PlaceholderColor = Colors.LightGray,
            TextColor = Colors.White,
            IsPassword = true,
            BackgroundColor = Color.FromArgb("#252A35"),
            HeightRequest = 55
        };

        var loginButton = new Button
        {
            Text = "LOGIN",
            BackgroundColor = Color.FromArgb("#D4AF37"),
            TextColor = Colors.Black,
            HeightRequest = 55,
            CornerRadius = 12
        };

        loginButton.Clicked += OnLoginClicked;

        var createButton = new Button
        {
            Text = "CREATE ACCOUNT",
            BackgroundColor = Colors.Transparent,
            TextColor = Color.FromArgb("#D4AF37"),
            BorderColor = Color.FromArgb("#D4AF37"),
            BorderWidth = 1,
            HeightRequest = 55,
            CornerRadius = 12
        };

        createButton.Clicked += OnCreateAccountClicked;

        var testDashboardButton = new Button
        {
            Text = "TEST DASHBOARD",
            BackgroundColor = Color.FromArgb("#263650"),
            TextColor = Colors.White,
            BorderColor = Color.FromArgb("#D4AF37"),
            BorderWidth = 1,
            HeightRequest = 48,
            CornerRadius = 12
        };

        testDashboardButton.Clicked += async (s, e) =>
        {
            await Navigation.PushAsync(new DashboardPage());
        };

        var content = new VerticalStackLayout
        {
            Padding = new Thickness(25, 40),
            Spacing = 20,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label
                {
                    Text = "NATIONAL SCHOOL PORTAL",
                    FontSize = 25,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#D4AF37"),
                    HorizontalTextAlignment = TextAlignment.Center
                },

                new Label
                {
                    Text = "One platform for learning and school communities",
                    FontSize = 14,
                    TextColor = Colors.White,
                    HorizontalTextAlignment = TextAlignment.Center
                },

                new BoxView
                {
                    HeightRequest = 2,
                    WidthRequest = 85,
                    Color = Color.FromArgb("#D4AF37"),
                    HorizontalOptions = LayoutOptions.Center
                },

                new Label
                {
                    Text = "Welcome Back",
                    FontSize = 28,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Colors.White,
                    HorizontalTextAlignment = TextAlignment.Center
                },

                emailEntry,
                passwordEntry,
                loginButton,
                createButton,
                testDashboardButton
            }
        };

        var backgroundImage = new Image
        {
            Source = "login_background.png",
            Aspect = Aspect.AspectFill,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill
        };

        var darkOverlay = new BoxView
        {
            Color = Color.FromArgb("#10182B"),
            Opacity = 0.25
        };

        var grid = new Grid();

        grid.Children.Add(backgroundImage);
        grid.Children.Add(darkOverlay);

        grid.Children.Add(new ScrollView
        {
            Content = content
        });

        Content = grid;
    }

    private async void OnLoginClicked(object? sender, EventArgs e)
    {
        await DisplayAlert(
            "Login",
            "Authentication will be connected next.",
            "OK");
    }

    private async void OnCreateAccountClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new RegisterPage());
    }
}
