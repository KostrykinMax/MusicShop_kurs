using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace UP03_MUSICSHOP
{
    public partial class MainWindow : Window
    {
        private readonly List<CartItem> _cart = new List<CartItem>();

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            string role = AppState.CurrentUser == null ? "Гость" : AppState.CurrentUser.Role;
            RoleText.Text = "Роль: " + role;
            UserText.Text = AppState.CurrentUser == null ? "Без регистрации" : AppState.CurrentUser.FullName;

            bool guest = AppState.IsGuest;
            bool client = AppState.IsClient;
            bool staff = AppState.IsOperator || AppState.IsAdmin;

            OrdersTab.Visibility = guest ? Visibility.Collapsed : Visibility.Visible;
            StockTab.Visibility = staff ? Visibility.Visible : Visibility.Collapsed;
            ReportsTab.Visibility = staff ? Visibility.Visible : Visibility.Collapsed;
            UsersTab.Visibility = AppState.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            StatusButton.Visibility = staff ? Visibility.Visible : Visibility.Collapsed;

            LoadCatalog();
            LoadReportProducts();
            if (!guest) LoadOrders();
            if (staff) LoadStock();
            if (AppState.IsAdmin) LoadUsers();
            RefreshCart();
            StatusText.Text = "Готово к работе.";
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            AppState.CurrentUser = null;
            new LoginWindow().Show();
            Close();
        }

        private string GetComboText(ComboBox box)
        {
            var item = box.SelectedItem as ComboBoxItem;
            return item == null ? "Все" : item.Content.ToString();
        }

        private void LoadCatalog()
        {
            string type = GetComboText(TypeFilter);
            string search = SearchBox.Text.Trim();
            ProductsGrid.ItemsSource = Db.GetProducts(type, search);
        }

        private void Search_Click(object sender, RoutedEventArgs e)
        {
            LoadCatalog();
            StatusText.Text = "Каталог обновлен.";
        }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            TypeFilter.SelectedIndex = 0;
            SearchBox.Text = "";
            LoadCatalog();
            StatusText.Text = "Фильтры сброшены.";
        }

        private void RefreshCart()
        {
            CartList.ItemsSource = null;
            CartList.ItemsSource = _cart;
            decimal sum = 0;
            foreach (var item in _cart) sum += item.Total;
            CartText.Text = "Корзина: " + _cart.Count + " поз., " + sum.ToString("N2") + " руб.";
        }

        private void AddToCart_Click(object sender, RoutedEventArgs e)
        {
            var p = ProductsGrid.SelectedItem as Product;
            if (p == null)
            {
                MessageBox.Show("Выберите товар в каталоге.");
                return;
            }

            CartItem found = null;
            foreach (var item in _cart)
            {
                if (item.ProductId == p.ProductId) found = item;
            }

            int limit = p.StockQty > 0 ? p.StockQty : 1;
            if (found == null)
            {
                _cart.Add(new CartItem
                {
                    ProductId = p.ProductId,
                    Title = p.DisplayName,
                    ProductType = p.ProductType,
                    UnitPrice = p.RetailPrice,
                    Quantity = 1,
                    StockQty = p.StockQty
                });
            }
            else
            {
                if (found.Quantity < limit) found.Quantity++;
                else
                {
                    MessageBox.Show("Достигнуто доступное количество. Уменьшите позицию или удалите её.");
                    return;
                }
            }

            RefreshCart();
            StatusText.Text = "Товар добавлен в корзину.";
        }

        private void RemoveFromCart_Click(object sender, RoutedEventArgs e)
        {
            var item = CartList.SelectedItem as CartItem;
            if (item == null)
            {
                MessageBox.Show("Выберите позицию в корзине.");
                return;
            }
            _cart.Remove(item);
            RefreshCart();
            StatusText.Text = "Позиция удалена из корзины.";
        }

        private void CreateOrder_Click(object sender, RoutedEventArgs e)
        {
            if (_cart.Count == 0)
            {
                MessageBox.Show("Корзина пуста. Добавьте товары.");
                return;
            }

            var win = new OrderWindow(_cart, AppState.CurrentUser);
            if (win.ShowDialog() == true)
            {
                _cart.Clear();
                RefreshCart();
                LoadCatalog();
                if (!AppState.IsGuest) LoadOrders();
                StatusText.Text = "Заказ оформлен. Номер: " + win.OrderNumber;
            }
        }

        private void LoadOrders()
        {
            int? uid = AppState.IsClient ? AppState.CurrentUser.UserId : (int?)null;
            OrdersGrid.ItemsSource = Db.GetOrders(uid);
        }

        private void RefreshOrders_Click(object sender, RoutedEventArgs e)
        {
            LoadOrders();
            StatusText.Text = "Список заказов обновлен.";
        }

        private void OrderInfo_Click(object sender, RoutedEventArgs e)
        {
            var o = OrdersGrid.SelectedItem as Order;
            if (o == null)
            {
                MessageBox.Show("Выберите заказ.");
                return;
            }

            var items = Db.GetOrderItems(o.OrderId);
            string text = "Заказ " + o.OrderNumber + "\n\n";
            text += "Клиент: " + o.CustomerName + "\n";
            text += "Телефон: " + o.Phone + "\n";
            if (!string.IsNullOrWhiteSpace(o.Email)) text += "Почта: " + o.Email + "\n";
            text += "Учетная запись: " + (string.IsNullOrWhiteSpace(o.UserFullName) ? "без регистрации" : o.UserFullName) + "\n";
            text += "Способ получения: " + o.DeliveryMethod + "\n";
            if (!string.IsNullOrWhiteSpace(o.DeliveryAddress)) text += "Адрес доставки: " + o.DeliveryAddress + "\n";
            text += "Статус: " + o.Status + "\n";
            text += "Дата: " + o.CreatedAt.ToString("dd.MM.yyyy HH:mm") + "\n";
            if (!string.IsNullOrWhiteSpace(o.Comment)) text += "Комментарий: " + o.Comment + "\n";
            text += "\nСостав заказа:\n";

            decimal total = 0;
            foreach (var item in items)
            {
                text += item.Quantity + " x " + item.Title + " по " + item.UnitPrice.ToString("N2") + " = " + item.Total.ToString("N2") + " руб.\n";
                total += item.Total;
            }
            text += "\nИтого: " + total.ToString("N2") + " руб.";

            MessageBox.Show(text, "Информация о заказе", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ChangeStatus_Click(object sender, RoutedEventArgs e)
        {
            var o = OrdersGrid.SelectedItem as Order;
            if (o == null)
            {
                MessageBox.Show("Выберите заказ.");
                return;
            }

            var win = new Window
            {
                Title = "Изменение статуса",
                Width = 360,
                Height = 160,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                ResizeMode = ResizeMode.NoResize
            };
            var grid = new Grid { Margin = new Thickness(16) };
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var label = new TextBlock { Text = "Новый статус заказа " + o.OrderNumber, Margin = new Thickness(0, 0, 0, 8) };
            Grid.SetRow(label, 0);
            var combo = new ComboBox
            {
                ItemsSource = new[] { "Новый", "В обработке", "Ожидает поступления", "Выполнен", "Отменен" },
                SelectedItem = o.Status,
                Margin = new Thickness(0, 0, 0, 12)
            };
            Grid.SetRow(combo, 1);
            var button = new Button { Content = "Сохранить", Width = 130, HorizontalAlignment = HorizontalAlignment.Right, IsDefault = true };
            Grid.SetRow(button, 2);
            button.Click += (s, args) =>
            {
                Db.UpdateOrderStatus(o.OrderId, combo.SelectedItem == null ? "Новый" : combo.SelectedItem.ToString());
                win.DialogResult = true;
                win.Close();
            };
            grid.Children.Add(label);
            grid.Children.Add(combo);
            grid.Children.Add(button);
            win.Content = grid;

            if (win.ShowDialog() == true)
            {
                LoadOrders();
                StatusText.Text = "Статус заказа обновлен.";
            }
        }

        private void LoadStock()
        {
            StockGrid.ItemsSource = Db.GetAllProducts();
        }

        private void RefreshStock_Click(object sender, RoutedEventArgs e)
        {
            LoadStock();
            StatusText.Text = "Склад обновлен.";
        }

        private void AddProduct_Click(object sender, RoutedEventArgs e)
        {
            var win = new ProductWindow(null);
            if (win.ShowDialog() == true)
            {
                LoadStock();
                LoadCatalog();
                LoadReportProducts();
                StatusText.Text = "Товар добавлен.";
            }
        }

        private void EditProduct_Click(object sender, RoutedEventArgs e)
        {
            var p = StockGrid.SelectedItem as Product;
            if (p == null)
            {
                MessageBox.Show("Выберите товар на складе.");
                return;
            }
            var win = new ProductWindow(p);
            if (win.ShowDialog() == true)
            {
                LoadStock();
                LoadCatalog();
                LoadReportProducts();
                StatusText.Text = "Товар обновлен.";
            }
        }

        private void DeleteProduct_Click(object sender, RoutedEventArgs e)
        {
            var p = StockGrid.SelectedItem as Product;
            if (p == null)
            {
                MessageBox.Show("Выберите товар на складе.");
                return;
            }
            if (MessageBox.Show("Удалить товар " + p.Title + "?", "Музыкальный магазин", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            Db.DeleteProduct(p.ProductId);
            LoadStock();
            LoadCatalog();
            LoadReportProducts();
            StatusText.Text = "Товар удален.";
        }

        private void LoadReportProducts()
        {
            var list = new List<Product> { new Product { ProductId = 0, Title = "Все товары" } };
            list.AddRange(Db.GetAllProducts());
            object old = ReportProduct.SelectedValue;
            ReportProduct.ItemsSource = list;
            ReportProduct.DisplayMemberPath = "DisplayName";
            ReportProduct.SelectedValuePath = "ProductId";
            if (old != null) ReportProduct.SelectedValue = old;
            else ReportProduct.SelectedIndex = 0;
            if (ReportFrom.SelectedDate == null) ReportFrom.SelectedDate = DateTime.Today.AddYears(-1);
            if (ReportTo.SelectedDate == null) ReportTo.SelectedDate = DateTime.Today;
        }

        private void ReportFilter_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded) RefreshReport();
        }

        private void RefreshReport()
        {
            string type = GetComboText(ReportType);
            int? pid = null;
            if (ReportProduct.SelectedValue != null)
            {
                int id = Convert.ToInt32(ReportProduct.SelectedValue);
                if (id > 0) pid = id;
            }
            ReportGrid.ItemsSource = Db.GetStockReport(type, pid, ReportFrom.SelectedDate, ReportTo.SelectedDate);
        }

        private void RefreshReport_Click(object sender, RoutedEventArgs e)
        {
            RefreshReport();
            StatusText.Text = "Отчет по остаткам построен.";
        }

        private void LoadUsers()
        {
            UsersGrid.ItemsSource = Db.GetUsers();
        }

        private void RefreshUsers_Click(object sender, RoutedEventArgs e)
        {
            LoadUsers();
            StatusText.Text = "Список пользователей обновлен.";
        }

        private void AddUser_Click(object sender, RoutedEventArgs e)
        {
            var win = new UserWindow(null);
            if (win.ShowDialog() == true)
            {
                LoadUsers();
                StatusText.Text = "Оператор добавлен.";
            }
        }

        private void EditUser_Click(object sender, RoutedEventArgs e)
        {
            var u = UsersGrid.SelectedItem as User;
            if (u == null)
            {
                MessageBox.Show("Выберите пользователя.");
                return;
            }
            var win = new UserWindow(u);
            if (win.ShowDialog() == true)
            {
                LoadUsers();
                StatusText.Text = "Пользователь обновлен.";
            }
        }

        private void DeleteUser_Click(object sender, RoutedEventArgs e)
        {
            var u = UsersGrid.SelectedItem as User;
            if (u == null)
            {
                MessageBox.Show("Выберите пользователя.");
                return;
            }
            if (u.Role == "Администратор")
            {
                MessageBox.Show("Нельзя удалить администратора.");
                return;
            }
            if (MessageBox.Show("Удалить пользователя " + u.FullName + "?", "Музыкальный магазин", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            Db.DeleteUser(u.UserId);
            LoadUsers();
            StatusText.Text = "Пользователь удален.";
        }
    }
}
