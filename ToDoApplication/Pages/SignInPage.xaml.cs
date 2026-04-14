using ToDoApplication.Services;

namespace ToDoApplication.Pages;

public partial class SignInPage : ContentPage
{
    private readonly ApiService _apiService = new ApiService();

    public SignInPage()
    {
        InitializeComponent();
    }

    private async void OnSignInClicked(object sender, EventArgs e)
    {
        var email = EmailEntry.Text?.Trim();
        var password = PasswordEntry.Text?.Trim();

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            await DisplayAlert("Error", "Please enter your email and password.", "OK");
            return;
        }

        SignInButton.IsEnabled = false;
        SignInButton.Text = "Signing in...";

        try
        {
            var (success, user, message) = await _apiService.SignInAsync(email, password);

            if (success && user != null)
            {
                UserSession.CurrentUser = user;

                Application.Current!.MainPage = new AppShell();
            }
            else
            {
                await DisplayAlert("Sign In Failed", message, "OK");
            }
        }
        finally
        {
            SignInButton.IsEnabled = true;
            SignInButton.Text = "Sign In";
        }
    }

    private async void OnSignUpClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new SignUpPage());
    }
}