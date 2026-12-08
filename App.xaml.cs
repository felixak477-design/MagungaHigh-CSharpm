namespace MagungaHigh;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();

        MainPage = new NavigationPage(new LoginPage())
        {
            BarBackgroundColor = Color.FromArgb("#10182B"),
            BarTextColor = Color.FromArgb("#D4AF37")
        };
    }
}
