using Microsoft.Maui.Controls;

namespace MagungaHigh;

public class LoginPage : ContentPage
{
    private readonly Entry emailEntry;
    private readonly Entry passwordEntry;
    private readonly Label logoLabel;

    private readonly FirebaseAuthService authService;
    private readonly FirebaseSessionService sessionService;

    private bool isBusy;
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

    public LoginPage()
    {
        Title = "ZENOVA";

        authService = new FirebaseAuthService();
        sessionService = new FirebaseSessionService();

        BackgroundColor = Color.FromArgb("#080F20");

        logoLabel = new Label
        {
            Text = "ZENOVA",
            FontSize = 39,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#D4AF37"),
            HorizontalTextAlignment = TextAlignment.Center,
            CharacterSpacing = 5
        };

        ApplyGlow(glowColors[0]);

        emailEntry = new Entry
        {
            Placeholder = "Email address",
            PlaceholderColor = Colors.LightGray,
            TextColor = Colors.White,
            Keyboard = Keyboard.Email,
            BackgroundColor = Color.FromArgb("#202B40"),
            HeightRequest = 55
        };

        passwordEntry = new Entry
        {
            Placeholder = "Password",
            PlaceholderColor = Colors.LightGray,
            TextColor = Colors.White,
            IsPassword = true,
            BackgroundColor = Color.FromArgb("#202B40"),
            HeightRequest = 55
        };

        emailEntry.Focused += async (s, e) =>
            await ChangeGlowAsync();

        passwordEntry.Focused += async (s, e) =>
            await ChangeGlowAsync();

        var welcomeLabel = new Label
        {
            Text = "Welcome to a new world of connection.",
            TextColor = Colors.White,
            FontSize = 17,
            HorizontalTextAlignment = TextAlignment.Center
        };

        var descriptionLabel = new Label
        {
            Text = "Connect with people, share ideas, discover opportunities and grow together.",
            TextColor = Color.FromArgb("#B8C2D6"),
            FontSize = 14,
            HorizontalTextAlignment = TextAlignment.Center,
            LineBreakMode = LineBreakMode.WordWrap
        };

        var loginButton = new Button
        {
            Text = "LOGIN",
            BackgroundColor = Color.FromArgb("#D4AF37"),
            TextColor = Colors.Black,
            FontAttributes = FontAttributes.Bold,
            FontSize = 17,
            HeightRequest = 55,
            CornerRadius = 14
        };

        loginButton.Clicked += LoginButton_Clicked;

        var registerButton = new Button
        {
            Text = "CREATE ACCOUNT",
            BackgroundColor = Colors.Transparent,
            TextColor = Color.FromArgb("#D4AF37"),
            FontAttributes = FontAttributes.Bold
        };

        registerButton.Clicked += async (s, e) =>
        {
            await Navigation.PushAsync(new RegisterPage());
        };

        var benefitsLabel = new Label
        {
            Text = "LEARN  •  CONNECT  •  SHARE  •  GROW",
            TextColor = Color.FromArgb("#D4AF37"),
            FontSize = 12,
            HorizontalTextAlignment = TextAlignment.Center,
            CharacterSpacing = 1
        };

        var mainLayout = new VerticalStackLayout
        {
            Padding = new Thickness(25, 55, 25, 30),
            Spacing = 19,
            Children =
            {
                new VerticalStackLayout
                {
                    Spacing = 8,
                    Children =
                    {
                        logoLabel,
                        welcomeLabel,
                        descriptionLabel
                    }
                },

                new Label
                {
                    Text = "SIGN IN TO CONTINUE",
                    TextColor = Color.FromArgb("#D4AF37"),
                    FontAttributes = FontAttributes.Bold,
                    FontSize = 13,
                    HorizontalTextAlignment = TextAlignment.Center
                },

                emailEntry,
                passwordEntry,
                loginButton,
                registerButton,

                benefitsLabel
            }
        };

        mainLayout.GestureRecognizers.Add(
            new TapGestureRecognizer
            {
                Command = new Command(async () =>
                {
                    await ChangeGlowAsync();
                })
            });

        Content = new ScrollView
        {
            Content = mainLayout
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

    private async Task ChangeGlowAsync()
    {
        if (isAnimating)
            return;

        isAnimating = true;

        try
        {
            glowIndex = (glowIndex + 1) % glowColors.Length;

            Color nextColor = glowColors[glowIndex];

            await logoLabel.ScaleTo(1.08, 130);

            ApplyGlow(nextColor);

            await logoLabel.ScaleTo(1.0, 180);
        }
        finally
        {
            isAnimating = false;
        }
    }

    private async void LoginButton_Clicked(
        object? sender, EventArgs e)
    {
        if (isBusy)
            return;

        string email = emailEntry.Text?.Trim() ?? "";
        string password = passwordEntry.Text ?? "";

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            await DisplayAlert(
                "Missing information",
                "Enter your email address and password.",
                "OK");

            return;
        }

        try
        {
            isBusy = true;

            var user = await authService.LoginAsync(
                email,
                password);

            await sessionService.SaveSessionAsync(user);

            await DisplayAlert(
                "Welcome to ZENOVA",
                "Your login was successful.",
                "Continue");

            Application.Current!.MainPage =
                new NavigationPage(new DashboardPage());
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Login failed",
                ex.Message,
                "OK");
        }
        finally
        {
            isBusy = false;
        }
    }
}
