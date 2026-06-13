using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;

namespace Game2048
{
    public class UserInfoExtended : UserInfo, INotifyPropertyChanged
    {
        private string _role;
        private bool _canEditRole;
        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public new string Role
        {
            get => _role;
            set { _role = value; OnPropertyChanged(); }
        }

        public bool CanEditRole
        {
            get => _canEditRole;
            set { _canEditRole = value; OnPropertyChanged(); }
        }
    }

    public partial class AdminWindow : Window
    {
        private Database db = new Database();
        private string currentUserRole;
        private string currentUserName;
        public List<KeyValuePair<string, string>> RolesList { get; set; }

        // Конструктор с двумя параметрами
        public AdminWindow(string loggedInUserRole, string currentUsername)
        {
            if (loggedInUserRole != "owner" && loggedInUserRole != "admin")
            {
                MessageBox.Show("У вас нет прав доступа к админ-панели.", "Ошибка доступа",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                Close();
                return;
            }

            currentUserRole = loggedInUserRole;
            currentUserName = currentUsername;
            InitializeComponent();
            LoadRoles();
            LoadUsers();
            this.DataContext = this;
        }

        private void LoadRoles()
        {
            RolesList = new List<KeyValuePair<string, string>>();
            if (currentUserRole == "owner")
            {
                RolesList.Add(new KeyValuePair<string, string>("admin", "Администратор"));
                RolesList.Add(new KeyValuePair<string, string>("user", "Пользователь"));
            }
            else if (currentUserRole == "admin")
            {
                RolesList.Add(new KeyValuePair<string, string>("user", "Пользователь"));
            }
        }

        private void LoadUsers()
        {
            var users = db.GetAllUsers();
            var extendedList = new List<UserInfoExtended>();
            foreach (var u in users)
            {
                bool canEdit = false;
                if (currentUserRole == "owner")
                {
                    canEdit = (u.Username != currentUserName);
                }
                else if (currentUserRole == "admin")
                {
                    canEdit = (u.Role == "user");
                }

                var ext = new UserInfoExtended
                {
                    UserID = u.UserID,
                    Username = u.Username,
                    RegistrationDate = u.RegistrationDate,
                    Role = u.Role,
                    TotalGames = u.TotalGames,
                    BestScore = u.BestScore,
                    CanEditRole = canEdit
                };
                extendedList.Add(ext);
            }
            UsersDataGrid.ItemsSource = extendedList;
        }

        private async void RoleComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var combo = sender as ComboBox;
            if (combo == null) return;
            var user = combo.DataContext as UserInfoExtended;
            if (user == null) return;
            string newRole = combo.SelectedValue?.ToString();
            if (string.IsNullOrEmpty(newRole) || user.Role == newRole) return;

            if (user.Role == "owner" && currentUserRole != "owner")
            {
                MessageBox.Show("Вы не можете изменить роль владельца.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                LoadUsers();
                return;
            }

            var result = MessageBox.Show($"Изменить роль пользователя '{user.Username}' с '{user.Role}' на '{newRole}'?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                if (db.UpdateUserRole(user.Username, newRole))
                {
                    MessageBox.Show("Роль успешно изменена.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadUsers();
                }
                else
                {
                    MessageBox.Show("Ошибка при изменении роли.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    LoadUsers();
                }
            }
            else
            {
                LoadUsers();
            }
        }

        private void DeleteUserButton_Click(object sender, RoutedEventArgs e)
        {
            Button btn = sender as Button;
            if (btn == null) return;
            string username = btn.Tag.ToString();

            var user = btn.DataContext as UserInfoExtended;
            if (user != null && user.Role == "owner")
            {
                MessageBox.Show("Нельзя удалить владельца.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Удалить пользователя '{username}'? Все его рекорды будут потеряны.",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                if (db.DeleteUser(username))
                {
                    MessageBox.Show("Пользователь удалён.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadUsers();
                }
                else
                {
                    MessageBox.Show("Ошибка при удалении пользователя.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadUsers();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}