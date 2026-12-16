using System;
using System.Windows;
using System.Windows.Controls;

namespace UP03_MUSICSHOP
{
    public partial class UserWindow : Window
    {
        private readonly User _source;

        public UserWindow(User user)
        {
            InitializeComponent();
            _source = user;
            TitleLabel.Text = user == null ? "Новый пользователь" : "Изменение пользователя";

            if (user == null) return;

            NameBox.Text = user.FullName;
            LoginBox.Text = user.Login;
            PhoneBox.Text = user.Phone;
            EmailBox.Text = user.Email;
            RoleBox.Text = user.Role;
            ActiveBox.IsChecked = user.IsActive;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameBox.Text) || string.IsNullOrWhiteSpace(LoginBox.Text))
            {
                MessageBox.Show("Укажите ФИО и логин.");
                return;
            }
            if (_source == null && string.IsNullOrWhiteSpace(PasswordBox.Password))
            {
                MessageBox.Show("Укажите пароль.");
                return;
            }

            var u = _source ?? new User();
            u.FullName = NameBox.Text.Trim();
            u.Login = LoginBox.Text.Trim();
            u.Password = PasswordBox.Password;
            u.Phone = PhoneBox.Text.Trim();
            u.Email = EmailBox.Text.Trim();
            u.Role = (RoleBox.SelectedItem as ComboBoxItem).Content.ToString();
            u.IsActive = ActiveBox.IsChecked == true;

            string error = Db.SaveUser(u);
            if (error != null)
            {
                MessageBox.Show(error);
                return;
            }

            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
