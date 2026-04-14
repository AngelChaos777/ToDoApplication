using System.Collections.ObjectModel;
using ToDoApplication.Models;
using ToDoApplication.Services;

namespace ToDoApplication.Pages;

public partial class ToDoPage : ContentPage
{
    private readonly ApiService _apiService = new ApiService();
    private ObservableCollection<ToDoClass> _tasks = new ObservableCollection<ToDoClass>();

    private bool _isLoadingTasks = false;

    public ToDoPage()
    {
        InitializeComponent();
        todoList.ItemsSource = _tasks;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadTasksAsync();
    }

    private async Task LoadTasksAsync()
    {
        _isLoadingTasks = true;
        try
        {
            if (UserSession.CurrentUser == null) return;

            var starredIds = TaskStore.StarredTasks.Select(x => x.item_id).ToHashSet();
            foreach (var existing in _tasks.Where(x => x.isStarred))
                starredIds.Add(existing.item_id);

            var (activeSuccess, activeTasks, _) = await _apiService.GetTasksAsync(UserSession.CurrentUser.id, "active");
            var (inactiveSuccess, inactiveTasks, _) = await _apiService.GetTasksAsync(UserSession.CurrentUser.id, "inactive");

            var activeById = new Dictionary<int, ToDoClass>();
            if (activeSuccess)
            {
                foreach (var task in activeTasks)
                    activeById[task.item_id] = task;
            }

            var inactiveById = new Dictionary<int, ToDoClass>();
            if (inactiveSuccess)
            {
                foreach (var task in inactiveTasks)
                    inactiveById[task.item_id] = task;
            }

            foreach (var task in activeById.Values.Concat(inactiveById.Values))
                task.isStarred = starredIds.Contains(task.item_id);

            ReplaceCollection(_tasks, activeById.Values.OrderByDescending(x => x.item_id));
            ReplaceCollection(TaskStore.Tasks, activeById.Values.Concat(inactiveById.Values).OrderByDescending(x => x.item_id));
            ReplaceCollection(TaskStore.StarredTasks, TaskStore.Tasks.Where(x => x.isStarred));
        }
        finally
        {
            _isLoadingTasks = false;
        }
    }

    private async void OnAddClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new AddToDoPage());
    }

    private async void OnClearClicked(object sender, EventArgs e)
    {
        var ok = await DisplayAlert("Clear Tasks", "Mark all tasks as done?", "Yes", "Cancel");
        if (!ok) return;

        var tasksToProcess = _tasks.ToList();
        var failedCount = 0;

        foreach (var task in tasksToProcess)
        {
            var (success, _) = await _apiService.ChangeStatusAsync(task.item_id, "inactive");
            if (!success)
                failedCount++;
        }

        await LoadTasksAsync();

        if (failedCount > 0)
            await DisplayAlert("Warning", $"{failedCount} task(s) could not be cleared.", "OK");
    }

    private void OnToggleMenuClicked(object sender, EventArgs e)
    {
        if (Shell.Current != null)
            Shell.Current.FlyoutIsPresented = !Shell.Current.FlyoutIsPresented;
    }

    private async void OnDeleteSwiped(object sender, EventArgs e)
    {
        var swipeItem = sender as SwipeItem;
        if (swipeItem?.BindingContext is ToDoClass todoItem)
        {
            var ok = await DisplayAlert("Confirm Delete", $"Delete '{todoItem.item_name}'?", "Yes", "Cancel");
            if (ok)
            {
                var (success, _) = await _apiService.DeleteTaskAsync(todoItem.item_id);
                if (success)
                {
                    RemoveTaskById(_tasks, todoItem.item_id);
                    RemoveTaskById(TaskStore.Tasks, todoItem.item_id);
                    RemoveTaskById(TaskStore.StarredTasks, todoItem.item_id);
                }
            }
        }
    }

    private void OnStarClicked(object sender, EventArgs e)
    {
        var button = sender as Button;
        if (button?.BindingContext is ToDoClass item)
        {
            item.isStarred = !item.isStarred;
            if (item.isStarred)
            {
                if (!TaskStore.StarredTasks.Any(x => x.item_id == item.item_id))
                    TaskStore.StarredTasks.Add(item);
            }
            else
            {
                RemoveTaskById(TaskStore.StarredTasks, item.item_id);
            }
        }
    }

    private async void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection != null && e.CurrentSelection.Count > 0
            && e.CurrentSelection[0] is ToDoClass item)
        {
            await Navigation.PushAsync(new EditToDoPage(item));
            ((CollectionView)sender).SelectedItem = null;
        }
    }

    private async void OnCheckBoxCheckedChanged(object sender, CheckedChangedEventArgs e)
    {
        if (_isLoadingTasks) return;

        if (sender is not CheckBox checkBox || checkBox.BindingContext is not ToDoClass task)
            return;

        var newStatus = e.Value ? "inactive" : "active";
        if (task.status == newStatus) return;

        var (success, message) = await _apiService.ChangeStatusAsync(task.item_id, newStatus);

        if (success)
            await LoadTasksAsync();
        else
        {
            task.status = newStatus == "inactive" ? "active" : "inactive";
            await DisplayAlert("Error", message, "OK");
        }
    }

    private static void ReplaceCollection(ObservableCollection<ToDoClass> target, IEnumerable<ToDoClass> source)
    {
        target.Clear();
        foreach (var item in source)
            target.Add(item);
    }

    private static void RemoveTaskById(ObservableCollection<ToDoClass> collection, int itemId)
    {
        for (var i = collection.Count - 1; i >= 0; i--)
        {
            if (collection[i].item_id == itemId)
                collection.RemoveAt(i);
        }
    }
}
