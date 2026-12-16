using System;
using System.Windows;

namespace UP03_MUSICSHOP
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Text = "";
            var user = Db.Login(LoginBox.Text.Trim(), PasswordBox.Password);
            if (user == null)
            {
                ErrorText.Text = "Неверный логин или пароль.";
                return;
            }
            if (!user.IsActive)
            {
                ErrorText.Text = "Учетная запись отключена.";
                return;
            }
            AppState.CurrentUser = user;
            new MainWindow().Show();
            Close();
        }

        private void Guest_Click(object sender, RoutedEventArgs e)
        {
            AppState.CurrentUser = null;
            new MainWindow().Show();
            Close();
        }

        private void Register_Click(object sender, RoutedEventArgs e)
        {
            new RegisterWindow().ShowDialog();
        }
    }
}
