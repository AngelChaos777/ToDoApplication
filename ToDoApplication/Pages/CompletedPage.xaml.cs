using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace ToDoApplication.Pages;

public partial class CompletedPage : ContentPage
{
    System.Collections.ObjectModel.ObservableCollection<ToDoApplication.Models.ToDoClass> _allTasks;
    System.Collections.ObjectModel.ObservableCollection<ToDoApplication.Models.ToDoClass> _completedTasks = new();

    public CompletedPage()
    {
        InitializeComponent();
        _allTasks = ToDoApplication.Services.TaskStore.Tasks;
        RefreshCompleted();
        completedList.ItemsSource = _completedTasks;

        _allTasks.CollectionChanged += AllTasks_CollectionChanged;

        foreach (var t in _allTasks)
            t.PropertyChanged += Item_PropertyChanged;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        RefreshCompleted();
    }

    void RefreshCompleted()
    {
        _completedTasks.Clear();
        foreach (var t in _allTasks.Where(x => x.status == "inactive"))
            _completedTasks.Add(t);
    }

    private void AllTasks_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems != null)
        {
            foreach (INotifyPropertyChanged ni in e.NewItems.Cast<INotifyPropertyChanged>())
                ni.PropertyChanged += Item_PropertyChanged;
        }
        if (e.OldItems != null)
        {
            foreach (INotifyPropertyChanged ni in e.OldItems.Cast<INotifyPropertyChanged>())
                ni.PropertyChanged -= Item_PropertyChanged;
        }

        RefreshCompleted();
    }

    private void Item_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ToDoApplication.Models.ToDoClass.status) || e.PropertyName == nameof(ToDoApplication.Models.ToDoClass.IsCompleted) || string.IsNullOrEmpty(e.PropertyName))
        {
            MainThread.BeginInvokeOnMainThread(() => RefreshCompleted());
        }
    }

    private async void OnEditClicked(object sender, EventArgs e)
    {
        if (sender is MenuItem mi && mi.CommandParameter is ToDoApplication.Models.ToDoClass item)
        {
            await Navigation.PushAsync(new EditCompletedPage(item));
        }
    }

    private async void OnUncompleteClicked(object sender, EventArgs e)
    {
        if (sender is MenuItem mi && mi.CommandParameter is ToDoApplication.Models.ToDoClass item)
        {
            var apiService = new ToDoApplication.Services.ApiService();
            var (success, message) = await apiService.ChangeStatusAsync(item.item_id, "active");
            if (success)
            {
                item.status = "active";
                RefreshCompleted();
            }
            else
            {
                await DisplayAlert("Error", message, "OK");
            }
        }
    }

    private void OnDeleteClicked(object sender, EventArgs e)
    {
        if (sender is MenuItem mi && mi.CommandParameter is ToDoApplication.Models.ToDoClass item)
        {
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                var ok = await DisplayAlert("Confirm Delete", "Delete this task?", "Delete", "Cancel");
                if (ok)
                {
                    var apiService = new ToDoApplication.Services.ApiService();
                    var (success, message) = await apiService.DeleteTaskAsync(item.item_id);
                    if (success)
                    {
                        _allTasks.Remove(item);
                        RefreshCompleted();
                    }
                    else
                    {
                        await DisplayAlert("Error", message, "OK");
                    }
                }
            });
        }
    }

    private async void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection != null && e.CurrentSelection.Count > 0 && e.CurrentSelection[0] is ToDoApplication.Models.ToDoClass item)
        {
            await Navigation.PushAsync(new EditCompletedPage(item));
            ((CollectionView)sender).SelectedItem = null;
        }
    }
}