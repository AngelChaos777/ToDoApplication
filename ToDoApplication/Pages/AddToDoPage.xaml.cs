using ToDoApplication.Services;

namespace ToDoApplication.Pages;

public partial class AddToDoPage : ContentPage
{
    private readonly ApiService _apiService = new ApiService();

    public AddToDoPage()
    {
        InitializeComponent();
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        var name = nameEntry.Text?.Trim();
        var description = descEntry.Text?.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            await DisplayAlert("Error", "Please enter a task name.", "OK");
            return;
        }

        if (UserSession.CurrentUser == null)
        {
            await DisplayAlert("Error", "No user session found. Please sign in again.", "OK");
            return;
        }

        var (success, message) = await _apiService.AddTaskAsync(
            name, description ?? string.Empty, UserSession.CurrentUser.id);

        if (success)
        {
            await Navigation.PopAsync();
        }
        else
        {
            await DisplayAlert("Error", message, "OK");
        }
    }
}