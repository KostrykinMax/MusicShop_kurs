using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace UP03_MUSICSHOP
{
    public static class Db
    {
        private static string Cs
        {
            get { return ConfigurationManager.ConnectionStrings["MusicShopDb"].ConnectionString; }
        }

        private static SqlConnection Conn()
        {
            return new SqlConnection(Cs);
        }

        public static User Login(string login, string password)
        {
            using (var con = Conn())
            {
                con.Open();
                var cmd = new SqlCommand("SELECT UserId, FullName, Login, Password, Phone, Email, Role, IsActive FROM ms_Users WHERE Login=@l AND Password=@p", con);
                cmd.Parameters.AddWithValue("@l", login);
                cmd.Parameters.AddWithValue("@p", password);
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return null;
                    return new User
                    {
                        UserId = (int)r["UserId"],
                        FullName = r["FullName"].ToString(),
                        Login = r["Login"].ToString(),
                        Password = r["Password"].ToString(),
                        Phone = r["Phone"] == DBNull.Value ? "" : r["Phone"].ToString(),
                        Email = r["Email"] == DBNull.Value ? "" : r["Email"].ToString(),
                        Role = r["Role"].ToString(),
                        IsActive = (bool)r["IsActive"]
                    };
                }
            }
        }

        public static string Register(User user)
        {
            using (var con = Conn())
            {
                con.Open();
                var check = new SqlCommand("SELECT COUNT(*) FROM ms_Users WHERE Login=@l", con);
                check.Parameters.AddWithValue("@l", user.Login);
                if ((int)check.ExecuteScalar() > 0) return "Такой логин уже существует.";

                var cmd = new SqlCommand(@"INSERT INTO ms_Users(FullName,Login,Password,Phone,Email,Role,IsActive)
                    VALUES(@f,@l,@p,@ph,@e,'Клиент',1)", con);
                cmd.Parameters.AddWithValue("@f", user.FullName);
                cmd.Parameters.AddWithValue("@l", user.Login);
                cmd.Parameters.AddWithValue("@p", user.Password);
                cmd.Parameters.AddWithValue("@ph", (object)user.Phone ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@e", (object)user.Email ?? DBNull.Value);
                cmd.ExecuteNonQuery();
                return null;
            }
        }

        public static List<Product> GetProducts(string type, string search)
        {
            var list = new List<Product>();
            using (var con = Conn())
            {
                con.Open();
                var sql = "SELECT * FROM ms_Products WHERE IsActive=1";
                if (!string.IsNullOrWhiteSpace(type) && type != "Все") sql += " AND ProductType=@t";
                if (!string.IsNullOrWhiteSpace(search)) sql += " AND (Title LIKE @s OR Artist LIKE @s OR Genre LIKE @s OR Manufacturer LIKE @s OR MediaType LIKE @s)";
                sql += " ORDER BY ProductType, Title";
                var cmd = new SqlCommand(sql, con);
                if (!string.IsNullOrWhiteSpace(type) && type != "Все") cmd.Parameters.AddWithValue("@t", type);
                if (!string.IsNullOrWhiteSpace(search)) cmd.Parameters.AddWithValue("@s", "%" + search + "%");
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read()) list.Add(ReadProduct(r));
                }
            }
            return list;
        }

        public static List<Product> GetAllProducts()
        {
            var list = new List<Product>();
            using (var con = Conn())
            {
                con.Open();
                var cmd = new SqlCommand("SELECT * FROM ms_Products ORDER BY ProductType, Title", con);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read()) list.Add(ReadProduct(r));
                }
            }
            return list;
        }

        private static Product ReadProduct(SqlDataReader r)
        {
            return new Product
            {
                ProductId = (int)r["ProductId"],
                ProductType = r["ProductType"].ToString(),
                Title = r["Title"].ToString(),
                Artist = r["Artist"] == DBNull.Value ? "" : r["Artist"].ToString(),
                Genre = r["Genre"] == DBNull.Value ? "" : r["Genre"].ToString(),
                Subgenre = r["Subgenre"] == DBNull.Value ? "" : r["Subgenre"].ToString(),
                MediaType = r["MediaType"] == DBNull.Value ? "" : r["MediaType"].ToString(),
                ReleaseYear = r["ReleaseYear"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["ReleaseYear"]),
                Manufacturer = r["Manufacturer"] == DBNull.Value ? "" : r["Manufacturer"].ToString(),
                RetailPrice = (decimal)r["RetailPrice"],
                WholesalePrice = (decimal)r["WholesalePrice"],
                StockQty = (int)r["StockQty"],
                Description = r["Description"] == DBNull.Value ? "" : r["Description"].ToString(),
                IsActive = (bool)r["IsActive"]
            };
        }

        public static void SaveProduct(Product p)
        {
            using (var con = Conn())
            {
                con.Open();
                SqlCommand cmd;
                if (p.ProductId == 0)
                {
                    cmd = new SqlCommand(@"INSERT INTO ms_Products(ProductType,Title,Artist,Genre,Subgenre,MediaType,ReleaseYear,Manufacturer,RetailPrice,WholesalePrice,StockQty,Description,IsActive)
                        VALUES(@pt,@title,@artist,@genre,@sub,@media,@year,@man,@rp,@wp,@qty,@desc,@act)", con);
                }
                else
                {
                    cmd = new SqlCommand(@"UPDATE ms_Products SET ProductType=@pt,Title=@title,Artist=@artist,Genre=@genre,Subgenre=@sub,MediaType=@media,ReleaseYear=@year,
                        Manufacturer=@man,RetailPrice=@rp,WholesalePrice=@wp,StockQty=@qty,Description=@desc,IsActive=@act WHERE ProductId=@id", con);
                    cmd.Parameters.AddWithValue("@id", p.ProductId);
                }
                cmd.Parameters.AddWithValue("@pt", p.ProductType);
                cmd.Parameters.AddWithValue("@title", p.Title);
                cmd.Parameters.AddWithValue("@artist", (object)p.Artist ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@genre", (object)p.Genre ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@sub", (object)p.Subgenre ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@media", (object)p.MediaType ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@year", (object)p.ReleaseYear ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@man", (object)p.Manufacturer ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@rp", p.RetailPrice);
                cmd.Parameters.AddWithValue("@wp", p.WholesalePrice);
                cmd.Parameters.AddWithValue("@qty", p.StockQty);
                cmd.Parameters.AddWithValue("@desc", (object)p.Description ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@act", p.IsActive);
                cmd.ExecuteNonQuery();
            }
        }

        public static void DeleteProduct(int id)
        {
            using (var con = Conn())
            {
                con.Open();
                var cmd = new SqlCommand("DELETE FROM ms_Products WHERE ProductId=@id", con);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
        }

        public static List<Order> GetOrders(int? userId)
        {
            var list = new List<Order>();
            using (var con = Conn())
            {
                con.Open();
                var sql = @"SELECT o.*, u.FullName AS UserFullName FROM ms_Orders o LEFT JOIN ms_Users u ON u.UserId=o.UserId";
                if (userId.HasValue) sql += " WHERE o.UserId=@uid";
                sql += " ORDER BY o.CreatedAt DESC";
                var cmd = new SqlCommand(sql, con);
                if (userId.HasValue) cmd.Parameters.AddWithValue("@uid", userId.Value);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new Order
                        {
                            OrderId = (int)r["OrderId"],
                            OrderNumber = r["OrderNumber"].ToString(),
                            UserId = r["UserId"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["UserId"]),
                            CustomerName = r["CustomerName"].ToString(),
                            Phone = r["Phone"].ToString(),
                            Email = r["Email"] == DBNull.Value ? "" : r["Email"].ToString(),
                            DeliveryMethod = r["DeliveryMethod"].ToString(),
                            DeliveryAddress = r["DeliveryAddress"] == DBNull.Value ? "" : r["DeliveryAddress"].ToString(),
                            Status = r["Status"].ToString(),
                            CreatedAt = (DateTime)r["CreatedAt"],
                            Comment = r["Comment"] == DBNull.Value ? "" : r["Comment"].ToString(),
                            UserFullName = r["UserFullName"] == DBNull.Value ? "" : r["UserFullName"].ToString()
                        });
                    }
                }
            }
            return list;
        }

        public static List<OrderItem> GetOrderItems(int orderId)
        {
            var list = new List<OrderItem>();
            using (var con = Conn())
            {
                con.Open();
                var cmd = new SqlCommand(@"SELECT oi.*, p.Title, p.ProductType, p.Artist FROM ms_OrderItems oi
                    JOIN ms_Products p ON p.ProductId=oi.ProductId WHERE oi.OrderId=@id", con);
                cmd.Parameters.AddWithValue("@id", orderId);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new OrderItem
                        {
                            OrderItemId = (int)r["OrderItemId"],
                            OrderId = (int)r["OrderId"],
                            ProductId = (int)r["ProductId"],
                            Title = r["Title"].ToString(),
                            ProductType = r["ProductType"].ToString(),
                            Artist = r["Artist"] == DBNull.Value ? "" : r["Artist"].ToString(),
                            Quantity = (int)r["Quantity"],
                            UnitPrice = (decimal)r["UnitPrice"]
                        });
                    }
                }
            }
            return list;
        }

        public static int CreateOrder(Order order, List<CartItem> items, out string orderNumber)
        {
            using (var con = Conn())
            {
                con.Open();
                var tx = con.BeginTransaction();
                try
                {
                    orderNumber = "ORD-" + DateTime.Now.ToString("yyyyMMddHHmmss");
                    var cmd = new SqlCommand(@"INSERT INTO ms_Orders(OrderNumber,UserId,CustomerName,Phone,Email,DeliveryMethod,DeliveryAddress,Status,CreatedAt,Comment)
                        VALUES(@n,@uid,@name,@phone,@email,@dm,@addr,@st,SYSDATETIME(),@com); SELECT SCOPE_IDENTITY();", con, tx);
                    cmd.Parameters.AddWithValue("@n", orderNumber);
                    cmd.Parameters.AddWithValue("@uid", (object)order.UserId ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@name", order.CustomerName);
                    cmd.Parameters.AddWithValue("@phone", order.Phone);
                    cmd.Parameters.AddWithValue("@email", (object)order.Email ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@dm", order.DeliveryMethod);
                    cmd.Parameters.AddWithValue("@addr", (object)order.DeliveryAddress ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@st", order.Status);
                    cmd.Parameters.AddWithValue("@com", (object)order.Comment ?? DBNull.Value);
                    int orderId = Convert.ToInt32(cmd.ExecuteScalar());

                    foreach (var item in items)
                    {
                        var cmdItem = new SqlCommand(@"INSERT INTO ms_OrderItems(OrderId,ProductId,Quantity,UnitPrice) VALUES(@oid,@pid,@q,@p)", con, tx);
                        cmdItem.Parameters.AddWithValue("@oid", orderId);
                        cmdItem.Parameters.AddWithValue("@pid", item.ProductId);
                        cmdItem.Parameters.AddWithValue("@q", item.Quantity);
                        cmdItem.Parameters.AddWithValue("@p", item.UnitPrice);
                        cmdItem.ExecuteNonQuery();

                        var cmdStock = new SqlCommand(@"UPDATE ms_Products SET StockQty = CASE WHEN StockQty >= @q THEN StockQty - @q ELSE 0 END WHERE ProductId=@pid", con, tx);
                        cmdStock.Parameters.AddWithValue("@q", item.Quantity);
                        cmdStock.Parameters.AddWithValue("@pid", item.ProductId);
                        cmdStock.ExecuteNonQuery();
                    }
                    tx.Commit();
                    return orderId;
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public static void UpdateOrderStatus(int orderId, string status)
        {
            using (var con = Conn())
            {
                con.Open();
                var cmd = new SqlCommand("UPDATE ms_Orders SET Status=@s WHERE OrderId=@id", con);
                cmd.Parameters.AddWithValue("@s", status);
                cmd.Parameters.AddWithValue("@id", orderId);
                cmd.ExecuteNonQuery();
            }
        }

        public static List<User> GetUsers()
        {
            var list = new List<User>();
            using (var con = Conn())
            {
                con.Open();
                var cmd = new SqlCommand("SELECT UserId, FullName, Login, Password, Phone, Email, Role, IsActive FROM ms_Users ORDER BY Role, FullName", con);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new User
                        {
                            UserId = (int)r["UserId"],
                            FullName = r["FullName"].ToString(),
                            Login = r["Login"].ToString(),
                            Password = r["Password"].ToString(),
                            Phone = r["Phone"] == DBNull.Value ? "" : r["Phone"].ToString(),
                            Email = r["Email"] == DBNull.Value ? "" : r["Email"].ToString(),
                            Role = r["Role"].ToString(),
                            IsActive = (bool)r["IsActive"]
                        });
                    }
                }
            }
            return list;
        }

        public static string SaveUser(User user)
        {
            using (var con = Conn())
            {
                con.Open();
                var check = new SqlCommand("SELECT COUNT(*) FROM ms_Users WHERE Login=@l AND UserId<>@id", con);
                check.Parameters.AddWithValue("@l", user.Login);
                check.Parameters.AddWithValue("@id", user.UserId);
                if ((int)check.ExecuteScalar() > 0) return "Такой логин уже существует.";

                SqlCommand cmd;
                if (user.UserId == 0)
                {
                    cmd = new SqlCommand(@"INSERT INTO ms_Users(FullName,Login,Password,Phone,Email,Role,IsActive)
                        VALUES(@f,@l,@p,@ph,@e,@r,@a)", con);
                }
                else
                {
                    cmd = new SqlCommand(@"UPDATE ms_Users SET FullName=@f,Login=@l,Phone=@ph,Email=@e,Role=@r,IsActive=@a,
                        Password=CASE WHEN @p='' THEN Password ELSE @p END WHERE UserId=@id", con);
                    cmd.Parameters.AddWithValue("@id", user.UserId);
                }
                cmd.Parameters.AddWithValue("@f", user.FullName);
                cmd.Parameters.AddWithValue("@l", user.Login);
                cmd.Parameters.AddWithValue("@p", (object)user.Password ?? "");
                cmd.Parameters.AddWithValue("@ph", (object)user.Phone ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@e", (object)user.Email ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@r", user.Role);
                cmd.Parameters.AddWithValue("@a", user.IsActive);
                cmd.ExecuteNonQuery();
                return null;
            }
        }

        public static void DeleteUser(int id)
        {
            using (var con = Conn())
            {
                con.Open();
                var cmd = new SqlCommand("DELETE FROM ms_Users WHERE UserId=@id", con);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
        }

        public static List<StockReportRow> GetStockReport(string type, int? productId, DateTime? from, DateTime? to)
        {
            var list = new List<StockReportRow>();
            using (var con = Conn())
            {
                con.Open();
                var sql = @"SELECT p.ProductId, p.ProductType, p.Title, p.Artist, p.Manufacturer, p.RetailPrice, p.WholesalePrice, p.StockQty,
                    ISNULL(SUM(CASE WHEN o.Status <> N'Отменен' AND (@from IS NULL OR o.CreatedAt >= @from)
                        AND (@to IS NULL OR o.CreatedAt < DATEADD(DAY,1,@to)) THEN oi.Quantity ELSE 0 END),0) AS SoldQty
                    FROM ms_Products p
                    LEFT JOIN ms_OrderItems oi ON oi.ProductId=p.ProductId
                    LEFT JOIN ms_Orders o ON o.OrderId=oi.OrderId
                    WHERE p.IsActive=1";
                if (!string.IsNullOrWhiteSpace(type) && type != "Все") sql += " AND p.ProductType=@t";
                if (productId.HasValue) sql += " AND p.ProductId=@pid";
                sql += " GROUP BY p.ProductId,p.ProductType,p.Title,p.Artist,p.Manufacturer,p.RetailPrice,p.WholesalePrice,p.StockQty ORDER BY p.ProductType,p.Title";
                var cmd = new SqlCommand(sql, con);
                if (!string.IsNullOrWhiteSpace(type) && type != "Все") cmd.Parameters.AddWithValue("@t", type);
                if (productId.HasValue) cmd.Parameters.AddWithValue("@pid", productId.Value);
                cmd.Parameters.AddWithValue("@from", (object)from ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@to", (object)to ?? DBNull.Value);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new StockReportRow
                        {
                            ProductId = (int)r["ProductId"],
                            ProductType = r["ProductType"].ToString(),
                            Title = r["Title"].ToString(),
                            Artist = r["Artist"] == DBNull.Value ? "" : r["Artist"].ToString(),
                            Manufacturer = r["Manufacturer"] == DBNull.Value ? "" : r["Manufacturer"].ToString(),
                            RetailPrice = (decimal)r["RetailPrice"],
                            WholesalePrice = (decimal)r["WholesalePrice"],
                            StockQty = (int)r["StockQty"],
                            SoldQty = Convert.ToInt32(r["SoldQty"])
                        });
                    }
                }
            }
            return list;
        }
    }
}
