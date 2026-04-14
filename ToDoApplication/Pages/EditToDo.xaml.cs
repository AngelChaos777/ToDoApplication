using ToDoApplication.Models;
using ToDoApplication.Services;

namespace ToDoApplication.Pages;

public partial class EditToDoPage : ContentPage
{
    private ToDoClass _item;
    private readonly ApiService _apiService = new ApiService();

    public EditToDoPage()
    {
        InitializeComponent();
        _item = ToDoApplication.Services.TaskStore.SelectedTask;
        BindingContext = _item;
    }

    public EditToDoPage(ToDoClass item)
    {
        InitializeComponent();
        _item = item;
        BindingContext = _item;
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_item.item_name))
        {
            await DisplayAlert("Error", "Task name is required.", "OK");
            return;
        }

        var (success, message) = await _apiService.UpdateTaskAsync(
            _item.item_id, _item.item_name.Trim(), _item.item_description?.Trim() ?? string.Empty);

        if (!success)
        {
            await DisplayAlert("Error", message, "OK");
            return;
        }

        await Navigation.PopAsync();
    }

    private async void OnDeleteClicked(object sender, EventArgs e)
    {
        var ok = await DisplayAlert("Confirm Delete", "Delete this task?", "Delete", "Cancel");
        if (ok)
        {
            var (success, message) = await _apiService.DeleteTaskAsync(_item.item_id);
            if (!success)
            {
                await DisplayAlert("Error", message, "OK");
                return;
            }

            TaskStore.Tasks.Remove(_item);
            TaskStore.StarredTasks.Remove(_item);
            await Navigation.PopAsync();
        }
    }
}