using ToDoApplication.Models;

namespace ToDoApplication.Services
{
    public static class UserSession
    {
        public static UserModel? CurrentUser { get; set; }

        public static void Clear()
        {
            CurrentUser = null;
        }

        public static bool IsLoggedIn => CurrentUser != null;
    }
}
