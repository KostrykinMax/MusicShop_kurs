using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace UP03_MUSICSHOP
{
    public partial class OrderWindow : Window
    {
        private readonly List<CartItem> _items;
        private readonly User _user;

        public string OrderNumber { get; private set; }

        public OrderWindow(List<CartItem> items, User user)
        {
            InitializeComponent();
            _items = items;
            _user = user;

            if (user != null)
            {
                NameBox.Text = user.FullName;
                PhoneBox.Text = user.Phone;
                EmailBox.Text = user.Email;
            }

            ItemsGrid.ItemsSource = _items;
            decimal sum = 0;
            foreach (var item in _items) sum += item.Total;
            TotalText.Text = "Итого: " + sum.ToString("N2") + " руб.";
        }

        private void Confirm_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameBox.Text) || string.IsNullOrWhiteSpace(PhoneBox.Text))
            {
                MessageBox.Show("Укажите ФИО и телефон покупателя.");
                return;
            }

            string delivery = (DeliveryBox.SelectedItem as ComboBoxItem).Content.ToString();
            string address = AddressBox.Text.Trim();
            if (delivery != "Самовывоз" && string.IsNullOrWhiteSpace(address))
            {
                MessageBox.Show("Укажите адрес доставки.");
                return;
            }

            var order = new Order
            {
                UserId = _user == null ? (int?)null : _user.UserId,
                CustomerName = NameBox.Text.Trim(),
                Phone = PhoneBox.Text.Trim(),
                Email = EmailBox.Text.Trim(),
                DeliveryMethod = delivery,
                DeliveryAddress = address,
                Status = "Новый",
                Comment = CommentBox.Text.Trim()
            };

            try
            {
                string number;
                int id = Db.CreateOrder(order, _items, out number);
                OrderNumber = number;
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения заказа: " + ex.Message);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
