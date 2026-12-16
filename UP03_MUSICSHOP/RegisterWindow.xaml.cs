using System;
using System.Windows;

namespace UP03_MUSICSHOP
{
    public partial class RegisterWindow : Window
    {
        public RegisterWindow()
        {
            InitializeComponent();
        }

        private void Register_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Text = "";
            if (string.IsNullOrWhiteSpace(FullNameBox.Text) || string.IsNullOrWhiteSpace(LoginBox.Text) || string.IsNullOrWhiteSpace(PasswordBox.Password))
            {
                ErrorText.Text = "Заполните ФИО, логин и пароль.";
                return;
            }
            if (PasswordBox.Password != ConfirmBox.Password)
            {
                ErrorText.Text = "Пароли не совпадают.";
                return;
            }

            var user = new User
            {
                FullName = FullNameBox.Text.Trim(),
                Login = LoginBox.Text.Trim(),
                Password = PasswordBox.Password,
                Phone = PhoneBox.Text.Trim(),
                Email = EmailBox.Text.Trim(),
                Role = "Клиент",
                IsActive = true
            };

            string error = Db.Register(user);
            if (error != null)
            {
                ErrorText.Text = error;
                return;
            }

            MessageBox.Show("Регистрация выполнена. Теперь войдите в систему.", "Музыкальный магазин");
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
