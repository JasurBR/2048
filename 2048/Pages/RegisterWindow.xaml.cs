using System;
using System.Windows;
using System.Windows.Input;

namespace Game2048
{
    public partial class RegisterWindow : Window
    {
        private Database db = new Database();
        public string LoggedInUser { get; private set; }
        public bool IsLoggedIn { get; private set; }
        public string UserRole { get; private set; }

        public RegisterWindow()
        {
            InitializeComponent();
            LoginUsername.KeyDown += OnKeyDown;
            LoginPassword.KeyDown += OnKeyDown;
            RegUsername.KeyDown += OnKeyDown;
            RegPassword.KeyDown += OnKeyDown;
            RegConfirmPassword.KeyDown += OnKeyDown;
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                if (LoginPanel.Visibility == Visibility.Visible) LoginButton_Click(sender, e);
                else RegisterButton_Click(sender, e);
            }
        }

        private void LoginTab_Click(object sender, RoutedEventArgs e)
        {
            LoginPanel.Visibility = Visibility.Visible;
            RegisterPanel.Visibility = Visibility.Collapsed;
            SetTabColors(isLogin: true);
            LoginMessage.Text = "";
            RegisterMessage.Text = "";
        }

        private void RegisterTab_Click(object sender, RoutedEventArgs e)
        {
            LoginPanel.Visibility = Visibility.Collapsed;
            RegisterPanel.Visibility = Visibility.Visible;
            SetTabColors(isLogin: false);
            LoginMessage.Text = "";
            RegisterMessage.Text = "";
        }

        private void SetTabColors(bool isLogin)
        {
            var activeBrush = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFrom("#8F7A66");
            var inactiveBrush = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFrom("#EEE4DA");
            var activeForeground = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFrom("White");
            var inactiveForeground = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFrom("#776E65");

            if (isLogin)
            {
                LoginTab.Background = activeBrush;
                LoginTab.Foreground = activeForeground;
                RegisterTab.Background = inactiveBrush;
                RegisterTab.Foreground = inactiveForeground;
            }
            else
            {
                RegisterTab.Background = activeBrush;
                RegisterTab.Foreground = activeForeground;
                LoginTab.Background = inactiveBrush;
                LoginTab.Foreground = inactiveForeground;
            }
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string username = LoginUsername.Text.Trim();
            string password = LoginPassword.Password;
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                LoginMessage.Text = "Введите имя и пароль!";
                return;
            }
            try
            {
                string role;
                if (db.CheckUser(username, password, out role))
                {
                    LoggedInUser = username;
                    IsLoggedIn = true;
                    UserRole = role;
                    DialogResult = true;
                    Close();
                }
                else
                {
                    LoginMessage.Text = "Неверное имя пользователя или пароль!";
                }
            }
            catch (Exception ex)
            {
                LoginMessage.Text = $"Ошибка: {ex.Message}";
            }
        }

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            string username = RegUsername.Text.Trim();
            string password = RegPassword.Password;
            string confirm = RegConfirmPassword.Password;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                RegisterMessage.Text = "Заполните все поля!";
                return;
            }
            if (password != confirm)
            {
                RegisterMessage.Text = "Пароли не совпадают!";
                return;
            }
            if (password.Length < 3)
            {
                RegisterMessage.Text = "Пароль должен содержать минимум 3 символа!";
                return;
            }

            try
            {
                string role = "user";
                if (!db.AnyUserExists()) role = "admin";

                if (db.RegisterUser(username, password, role))
                {
                    RegisterMessage.Text = $"Регистрация успешна! Теперь войдите. {(role == "admin" ? "Вы первый пользователь и получили права администратора." : "")}";
                    RegisterMessage.Foreground = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFrom("#27AE60");

                    LoginTab_Click(sender, e);
                    LoginUsername.Text = username;
                    LoginPassword.Password = "";
                }
                else
                {
                    RegisterMessage.Text = "Пользователь с таким именем уже существует!";
                }
            }
            catch (Exception ex)
            {
                RegisterMessage.Text = $"Ошибка: {ex.Message}";
                RegisterMessage.Foreground = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFrom("#E74C3C");
            }
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            IsLoggedIn = false;
            DialogResult = false;
            Close();
        }
    }
}