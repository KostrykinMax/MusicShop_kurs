using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace UP03_MUSICSHOP
{
    public partial class ProductWindow : Window
    {
        private readonly Product _source;

        public ProductWindow(Product product)
        {
            InitializeComponent();
            _source = product;
            TitleLabel.Text = product == null ? "Новый товар" : "Изменение товара";

            if (product == null) return;

            TypeBox.Text = product.ProductType;
            NameBox.Text = product.Title;
            ArtistBox.Text = product.Artist;
            GenreBox.Text = product.Genre;
            SubgenreBox.Text = product.Subgenre;
            MediaBox.Text = product.MediaType;
            YearBox.Text = product.ReleaseYear == null ? "" : product.ReleaseYear.ToString();
            ManufacturerBox.Text = product.Manufacturer;
            RetailBox.Text = product.RetailPrice.ToString("F2", CultureInfo.InvariantCulture);
            WholesaleBox.Text = product.WholesalePrice.ToString("F2", CultureInfo.InvariantCulture);
            StockBox.Text = product.StockQty.ToString();
            DescriptionBox.Text = product.Description;
            ActiveBox.IsChecked = product.IsActive;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameBox.Text))
            {
                MessageBox.Show("Укажите название товара.");
                return;
            }

            decimal retail, wholesale;
            int stock, year = 0;
            if (!decimal.TryParse(RetailBox.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out retail) ||
                !decimal.TryParse(WholesaleBox.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out wholesale) ||
                !int.TryParse(StockBox.Text, out stock))
            {
                MessageBox.Show("Проверьте цены и количество.");
                return;
            }
            if (!string.IsNullOrWhiteSpace(YearBox.Text) && !int.TryParse(YearBox.Text, out year))
            {
                MessageBox.Show("Год выпуска должен быть числом.");
                return;
            }

            var p = _source ?? new Product();
            p.ProductType = (TypeBox.SelectedItem as ComboBoxItem).Content.ToString();
            p.Title = NameBox.Text.Trim();
            p.Artist = ArtistBox.Text.Trim();
            p.Genre = GenreBox.Text.Trim();
            p.Subgenre = SubgenreBox.Text.Trim();
            p.MediaType = MediaBox.Text.Trim();
            p.ReleaseYear = string.IsNullOrWhiteSpace(YearBox.Text) ? (int?)null : year;
            p.Manufacturer = ManufacturerBox.Text.Trim();
            p.RetailPrice = retail;
            p.WholesalePrice = wholesale;
            p.StockQty = stock;
            p.Description = DescriptionBox.Text.Trim();
            p.IsActive = ActiveBox.IsChecked == true;

            Db.SaveProduct(p);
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
