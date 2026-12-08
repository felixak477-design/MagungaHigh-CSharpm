namespace MagungaHigh;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
    }

    private async void OnLoginClicked(
        object sender,
        EventArgs e)
    {
        await DisplayAlert(
            "Login",
            "The login screen will be added next.",
            "OK");
    }

    private async void OnRegisterClicked(
        object sender,
        EventArgs e)
    {
        await DisplayAlert(
            "Create Account",
            "The registration screen will be added next.",
            "OK");
    }
}
