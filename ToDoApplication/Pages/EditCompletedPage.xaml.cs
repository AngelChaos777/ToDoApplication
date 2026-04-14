using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ToDoApplication.Services;

namespace ToDoApplication.Pages;

public partial class EditCompletedPage : ContentPage
{
    private ToDoApplication.Models.ToDoClass _item;
    private readonly ApiService _apiService = new ApiService();

    public EditCompletedPage(ToDoApplication.Models.ToDoClass item)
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

            RemoveTaskById(TaskStore.Tasks, _item.item_id);
            RemoveTaskById(TaskStore.StarredTasks, _item.item_id);
            await Navigation.PopAsync();
        }
    }

    private static void RemoveTaskById(System.Collections.ObjectModel.ObservableCollection<ToDoApplication.Models.ToDoClass> collection, int itemId)
    {
        for (var i = collection.Count - 1; i >= 0; i--)
        {
            if (collection[i].item_id == itemId)
                collection.RemoveAt(i);
        }
    }
}