using System;

namespace UP03_MUSICSHOP
{
    public class User
    {
        public int UserId { get; set; }
        public string FullName { get; set; }
        public string Login { get; set; }
        public string Password { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Role { get; set; }
        public bool IsActive { get; set; }
    }

    public class Product
    {
        public int ProductId { get; set; }
        public string ProductType { get; set; }
        public string Title { get; set; }
        public string Artist { get; set; }
        public string Genre { get; set; }
        public string Subgenre { get; set; }
        public string MediaType { get; set; }
        public int? ReleaseYear { get; set; }
        public string Manufacturer { get; set; }
        public decimal RetailPrice { get; set; }
        public decimal WholesalePrice { get; set; }
        public int StockQty { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }

        public string DisplayName
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Artist))
                    return Title;
                return Artist + " - " + Title;
            }
        }
    }

    public class Order
    {
        public int OrderId { get; set; }
        public string OrderNumber { get; set; }
        public int? UserId { get; set; }
        public string CustomerName { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string DeliveryMethod { get; set; }
        public string DeliveryAddress { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Comment { get; set; }
        public string UserFullName { get; set; }
    }

    public class OrderItem
    {
        public int OrderItemId { get; set; }
        public int OrderId { get; set; }
        public int ProductId { get; set; }
        public string Title { get; set; }
        public string ProductType { get; set; }
        public string Artist { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Total { get { return Quantity * UnitPrice; } }
    }

    public class CartItem
    {
        public int ProductId { get; set; }
        public string Title { get; set; }
        public string ProductType { get; set; }
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public int StockQty { get; set; }
        public decimal Total { get { return Quantity * UnitPrice; } }
        public string DisplayText { get { return Title + " x" + Quantity + " = " + Total.ToString("N2") + " руб."; } }
    }

    public class StockReportRow
    {
        public int ProductId { get; set; }
        public string ProductType { get; set; }
        public string Title { get; set; }
        public string Artist { get; set; }
        public string Manufacturer { get; set; }
        public decimal RetailPrice { get; set; }
        public decimal WholesalePrice { get; set; }
        public int StockQty { get; set; }
        public int SoldQty { get; set; }
    }

    public static class AppState
    {
        public static User CurrentUser { get; set; }
        public static bool IsGuest { get { return CurrentUser == null; } }
        public static bool IsClient { get { return CurrentUser != null && CurrentUser.Role == "Клиент"; } }
        public static bool IsOperator { get { return CurrentUser != null && CurrentUser.Role == "Оператор"; } }
        public static bool IsAdmin { get { return CurrentUser != null && CurrentUser.Role == "Администратор"; } }
    }
}
