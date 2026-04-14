using ToDoApplication.Services;

namespace ToDoApplication.Pages;

public partial class ProfilePage : ContentPage
{
    public ProfilePage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (UserSession.CurrentUser != null)
        {
            UserNameLabel.Text = UserSession.CurrentUser.FullName;
            UserEmailLabel.Text = $"Email: {UserSession.CurrentUser.email}";
        }
    }

    private void OnLogoutClicked(object sender, EventArgs e)
    {
        UserSession.Clear();
        TaskStore.Tasks.Clear();

        Application.Current!.MainPage = new NavigationPage(new SignInPage());
    }
}