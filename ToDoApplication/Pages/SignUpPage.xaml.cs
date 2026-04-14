using ToDoApplication.Services;

namespace ToDoApplication.Pages;

public partial class SignUpPage : ContentPage
{
    private readonly ApiService _apiService = new ApiService();

    public SignUpPage()
    {
        InitializeComponent();
    }

    private async void OnCreateClicked(object sender, EventArgs e)
    {
        var firstName = FirstNameEntry.Text?.Trim();
        var lastName = LastNameEntry.Text?.Trim();
        var email = EmailEntry.Text?.Trim();
        var password = PasswordEntry.Text?.Trim();
        var confirmPassword = ConfirmPasswordEntry.Text?.Trim();

        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
        {
            await DisplayAlert("Error", "Please enter your first and last name.", "OK");
            return;
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            await DisplayAlert("Error", "Please enter your email.", "OK");
            return;
        }

        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
        {
            await DisplayAlert("Error", "Password must be at least 6 characters.", "OK");
            return;
        }

        if (password != confirmPassword)
        {
            await DisplayAlert("Error", "Passwords do not match.", "OK");
            return;
        }

        CreateButton.IsEnabled = false;
        CreateButton.Text = "Creating account...";

        try
        {
            var (success, message) = await _apiService.SignUpAsync(
                firstName, lastName, email, password, confirmPassword);

            if (success)
            {
                await DisplayAlert("Success", message, "OK");
                await Navigation.PopAsync();
            }
            else
            {
                await DisplayAlert("Sign Up Failed", message, "OK");
            }
        }
        finally
        {
            CreateButton.IsEnabled = true;
            CreateButton.Text = "Create Account";
        }
    }

    private async void OnSignInClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}