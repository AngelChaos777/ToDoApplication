using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ToDoApplication.Models;

public class ToDoClass : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public int item_id { get; set; }
    public int user_id { get; set; }

    private string _item_name = "";
    public string item_name
    {
        get => _item_name;
        set { if (_item_name != value) { _item_name = value; OnPropertyChanged(); } }
    }

    private string _item_description = "";
    public string item_description
    {
        get => _item_description;
        set { if (_item_description != value) { _item_description = value; OnPropertyChanged(); } }
    }

    private string _status = "active";
    public string status
    {
        get => _status;
        set
        {
            if (_status != value)
            {
                _status = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsCompleted));
            }
        }
    }

    private bool _isStarred;
    public bool isStarred
    {
        get => _isStarred;
        set { if (_isStarred != value) { _isStarred = value; OnPropertyChanged(); } }
    }

    public bool IsCompleted
    {
        get => status == "inactive";
        set => status = value ? "inactive" : "active";
    }
}