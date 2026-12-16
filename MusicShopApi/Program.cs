using Microsoft.Data.SqlClient;
using System.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();


var cs = builder.Configuration.GetConnectionString("MusicShop")
    ?? "Server=stud-mssql.sttec.yar.ru,38325;Database=user42_db;User Id=user42_db;Password=user42;TrustServerCertificate=True;Encrypt=False;";

var app = builder.Build();



static SqlConnection Conn(string cs) => new SqlConnection(cs);

app.MapPost("/api/auth/login", async (LoginRequest req) =>
{
    using var con = Conn(cs);
    await con.OpenAsync();
    using var cmd = new SqlCommand("SELECT UserId, FullName, Login, Phone, Email, Role, IsActive FROM ms_Users WHERE Login=@l AND Password=@p", con);
    cmd.Parameters.AddWithValue("@l", req.Login ?? "");
    cmd.Parameters.AddWithValue("@p", req.Password ?? "");
    using var r = await cmd.ExecuteReaderAsync();
    if (!r.Read()) return Results.Json(new { error = "Неверный логин или пароль." }, statusCode: 401);
    if (!Convert.ToBoolean(r["IsActive"])) return Results.Json(new { error = "Учетная запись отключена." }, statusCode: 403);
    return Results.Ok(new
    {
        userId = (int)r["UserId"],
        fullName = r["FullName"].ToString(),
        login = r["Login"].ToString(),
        phone = r["Phone"]?.ToString(),
        email = r["Email"]?.ToString(),
        role = r["Role"].ToString()
    });
});

app.MapPost("/api/auth/register", async (RegisterRequest req) =>
{
    if (string.IsNullOrWhiteSpace(req.Login) || string.IsNullOrWhiteSpace(req.Password) || string.IsNullOrWhiteSpace(req.FullName))
        return Results.BadRequest(new { error = "Заполните ФИО, логин и пароль." });
    using var con = Conn(cs);
    await con.OpenAsync();
    using (var check = new SqlCommand("SELECT COUNT(*) FROM ms_Users WHERE Login=@l", con))
    {
        check.Parameters.AddWithValue("@l", req.Login);
        if (Convert.ToInt32(await check.ExecuteScalarAsync()) > 0)
            return Results.Conflict(new { error = "Такой логин уже существует." });
    }
    using var cmd = new SqlCommand(@"INSERT INTO ms_Users(FullName,Login,Password,Phone,Email,Role,IsActive)
        VALUES(@f,@l,@p,@ph,@e,'Клиент',1); SELECT SCOPE_IDENTITY();", con);
    cmd.Parameters.AddWithValue("@f", req.FullName);
    cmd.Parameters.AddWithValue("@l", req.Login);
    cmd.Parameters.AddWithValue("@p", req.Password);
    cmd.Parameters.AddWithValue("@ph", (object?)req.Phone ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@e", (object?)req.Email ?? DBNull.Value);
    var id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
    return Results.Ok(new { userId = id, message = "Регистрация выполнена." });
});

app.MapGet("/api/products", async (string? type, string? search) =>
{
    using var con = Conn(cs);
    await con.OpenAsync();
    var sql = "SELECT * FROM ms_Products WHERE IsActive=1";
    if (!string.IsNullOrWhiteSpace(type)) sql += " AND ProductType=@t";
    if (!string.IsNullOrWhiteSpace(search)) sql += " AND (Title LIKE @s OR Artist LIKE @s OR Genre LIKE @s OR Manufacturer LIKE @s)";
    sql += " ORDER BY ProductType, Title";
    using var cmd = new SqlCommand(sql, con);
    if (!string.IsNullOrWhiteSpace(type)) cmd.Parameters.AddWithValue("@t", type);
    if (!string.IsNullOrWhiteSpace(search)) cmd.Parameters.AddWithValue("@s", "%" + search + "%");
    var list = new List<Dictionary<string, object?>>();
    using var r = await cmd.ExecuteReaderAsync();
    while (await r.ReadAsync())
    {
        list.Add(RowToDict(r));
    }
    return Results.Ok(list);
});

app.MapGet("/api/products/{id:int}", async (int id) =>
{
    using var con = Conn(cs);
    await con.OpenAsync();
    using var cmd = new SqlCommand("SELECT * FROM ms_Products WHERE ProductId=@id", con);
    cmd.Parameters.AddWithValue("@id", id);
    using var r = await cmd.ExecuteReaderAsync();
    if (!await r.ReadAsync()) return Results.NotFound();
    return Results.Ok(RowToDict(r));
});

app.MapPost("/api/products", async (ProductDto p) =>
{
    using var con = Conn(cs);
    await con.OpenAsync();
    using var cmd = new SqlCommand(@"INSERT INTO ms_Products(ProductType,Title,Artist,Genre,Subgenre,MediaType,ReleaseYear,Manufacturer,RetailPrice,WholesalePrice,StockQty,Description,IsActive)
        VALUES(@pt,@title,@artist,@genre,@sub,@media,@year,@man,@rp,@wp,@qty,@desc,1); SELECT SCOPE_IDENTITY();", con);
    AddProductParams(cmd, p);
    var id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
    return Results.Ok(new { productId = id });
});

app.MapPut("/api/products/{id:int}", async (int id, ProductDto p) =>
{
    using var con = Conn(cs);
    await con.OpenAsync();
    using var cmd = new SqlCommand(@"UPDATE ms_Products SET ProductType=@pt,Title=@title,Artist=@artist,Genre=@genre,Subgenre=@sub,MediaType=@media,
        ReleaseYear=@year,Manufacturer=@man,RetailPrice=@rp,WholesalePrice=@wp,StockQty=@qty,Description=@desc WHERE ProductId=@id", con);
    cmd.Parameters.AddWithValue("@id", id);
    AddProductParams(cmd, p);
    var n = await cmd.ExecuteNonQueryAsync();
    return n == 0 ? Results.NotFound() : Results.Ok(new { message = "Товар обновлен." });
});

app.MapGet("/api/orders", async (int? userId) =>
{
    using var con = Conn(cs);
    await con.OpenAsync();
    var sql = @"SELECT o.*, u.FullName AS UserFullName FROM ms_Orders o LEFT JOIN ms_Users u ON u.UserId=o.UserId";
    if (userId.HasValue) sql += " WHERE o.UserId=@uid";
    sql += " ORDER BY o.CreatedAt DESC";
    using var cmd = new SqlCommand(sql, con);
    if (userId.HasValue) cmd.Parameters.AddWithValue("@uid", userId.Value);
    var list = new List<Dictionary<string, object?>>();
    using var r = await cmd.ExecuteReaderAsync();
    while (await r.ReadAsync()) list.Add(RowToDict(r));
    return Results.Ok(list);
});

app.MapGet("/api/orders/{id:int}", async (int id) =>
{
    using var con = Conn(cs);
    await con.OpenAsync();
    using var cmd = new SqlCommand(@"SELECT o.*, u.FullName AS UserFullName FROM ms_Orders o LEFT JOIN ms_Users u ON u.UserId=o.UserId WHERE o.OrderId=@id", con);
    cmd.Parameters.AddWithValue("@id", id);
    using var r = await cmd.ExecuteReaderAsync();
    if (!await r.ReadAsync()) return Results.NotFound();
    var order = RowToDict(r);
    await r.CloseAsync();
    using var cmd2 = new SqlCommand(@"SELECT oi.*, p.Title, p.ProductType, p.Artist FROM ms_OrderItems oi JOIN ms_Products p ON p.ProductId=oi.ProductId WHERE oi.OrderId=@id", con);
    cmd2.Parameters.AddWithValue("@id", id);
    var items = new List<Dictionary<string, object?>>();
    using var r2 = await cmd2.ExecuteReaderAsync();
    while (await r2.ReadAsync()) items.Add(RowToDict(r2));
    order["items"] = items;
    return Results.Ok(order);
});

app.MapPost("/api/orders", async (CreateOrderRequest req) =>
{
    if (req.Items == null || req.Items.Count == 0) return Results.BadRequest(new { error = "Добавьте товары в заказ." });
    using var con = Conn(cs);
    await con.OpenAsync();
    using var tx = con.BeginTransaction();
    try
    {
        var number = "ORD-" + DateTime.Now.ToString("yyyyMMddHHmmss");
        using var cmd = new SqlCommand(@"INSERT INTO ms_Orders(OrderNumber,UserId,CustomerName,Phone,Email,DeliveryMethod,DeliveryAddress,Status,CreatedAt,Comment)
            VALUES(@n,@uid,@name,@phone,@email,@dm,@addr,@st,SYSDATETIME(),@com); SELECT SCOPE_IDENTITY();", con, tx);
        cmd.Parameters.AddWithValue("@n", number);
        cmd.Parameters.AddWithValue("@uid", (object?)req.UserId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@name", req.CustomerName ?? "");
        cmd.Parameters.AddWithValue("@phone", req.Phone ?? "");
        cmd.Parameters.AddWithValue("@email", (object?)req.Email ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@dm", req.DeliveryMethod ?? "Самовывоз");
        cmd.Parameters.AddWithValue("@addr", (object?)req.DeliveryAddress ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@st", "Новый");
        cmd.Parameters.AddWithValue("@com", (object?)req.Comment ?? DBNull.Value);
        var orderId = Convert.ToInt32(await cmd.ExecuteScalarAsync());

        foreach (var item in req.Items)
        {
            using var cmdItem = new SqlCommand(@"INSERT INTO ms_OrderItems(OrderId,ProductId,Quantity,UnitPrice) VALUES(@oid,@pid,@q,@p)", con, tx);
            cmdItem.Parameters.AddWithValue("@oid", orderId);
            cmdItem.Parameters.AddWithValue("@pid", item.ProductId);
            cmdItem.Parameters.AddWithValue("@q", item.Quantity);
            cmdItem.Parameters.AddWithValue("@p", item.UnitPrice);
            await cmdItem.ExecuteNonQueryAsync();

            using var cmdStock = new SqlCommand(@"UPDATE ms_Products SET StockQty = CASE WHEN StockQty >= @q THEN StockQty - @q ELSE 0 END WHERE ProductId=@pid", con, tx);
            cmdStock.Parameters.AddWithValue("@q", item.Quantity);
            cmdStock.Parameters.AddWithValue("@pid", item.ProductId);
            await cmdStock.ExecuteNonQueryAsync();
        }

        tx.Commit();
        return Results.Ok(new { orderId, orderNumber = number });
    }
    catch (Exception ex)
    {
        tx.Rollback();
        return Results.Problem(ex.Message);
    }
});

app.MapPut("/api/orders/{id:int}/status", async (int id, StatusRequest req) =>
{
    using var con = Conn(cs);
    await con.OpenAsync();
    using var cmd = new SqlCommand("UPDATE ms_Orders SET Status=@s WHERE OrderId=@id", con);
    cmd.Parameters.AddWithValue("@s", req.Status ?? "Новый");
    cmd.Parameters.AddWithValue("@id", id);
    var n = await cmd.ExecuteNonQueryAsync();
    return n == 0 ? Results.NotFound() : Results.Ok(new { message = "Статус обновлен." });
});

app.MapGet("/api/reports/stock", async (string? type, int? productId, DateTime? from, DateTime? to) =>
{
    using var con = Conn(cs);
    await con.OpenAsync();
    var sql = @"SELECT p.ProductId, p.ProductType, p.Title, p.Artist, p.Manufacturer, p.RetailPrice, p.WholesalePrice, p.StockQty,
        ISNULL(SUM(CASE WHEN o.Status <> N'Отменен' AND (@from IS NULL OR o.CreatedAt >= @from)
            AND (@to IS NULL OR o.CreatedAt < DATEADD(DAY,1,@to)) THEN oi.Quantity ELSE 0 END),0) AS SoldQty
        FROM ms_Products p
        LEFT JOIN ms_OrderItems oi ON oi.ProductId=p.ProductId
        LEFT JOIN ms_Orders o ON o.OrderId=oi.OrderId
        WHERE p.IsActive=1";
    if (!string.IsNullOrWhiteSpace(type)) sql += " AND p.ProductType=@t";
    if (productId.HasValue) sql += " AND p.ProductId=@pid";
    sql += " GROUP BY p.ProductId,p.ProductType,p.Title,p.Artist,p.Manufacturer,p.RetailPrice,p.WholesalePrice,p.StockQty ORDER BY p.ProductType,p.Title";
    using var cmd = new SqlCommand(sql, con);
    if (!string.IsNullOrWhiteSpace(type)) cmd.Parameters.AddWithValue("@t", type);
    if (productId.HasValue) cmd.Parameters.AddWithValue("@pid", productId.Value);
    cmd.Parameters.AddWithValue("@from", (object?)from ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@to", (object?)to ?? DBNull.Value);
    var list = new List<Dictionary<string, object?>>();
    using var r = await cmd.ExecuteReaderAsync();
    while (await r.ReadAsync()) list.Add(RowToDict(r));
    return Results.Ok(list);
});

app.MapGet("/api/users", async () =>
{
    using var con = Conn(cs);
    await con.OpenAsync();
    using var cmd = new SqlCommand("SELECT UserId, FullName, Login, Phone, Email, Role, IsActive FROM ms_Users ORDER BY Role, FullName", con);
    var list = new List<Dictionary<string, object?>>();
    using var r = await cmd.ExecuteReaderAsync();
    while (await r.ReadAsync()) list.Add(RowToDict(r));
    return Results.Ok(list);
});

app.MapPost("/api/users", async (UserDto req) =>
{
    using var con = Conn(cs);
    await con.OpenAsync();
    using var check = new SqlCommand("SELECT COUNT(*) FROM ms_Users WHERE Login=@l", con);
    check.Parameters.AddWithValue("@l", req.Login ?? "");
    if (Convert.ToInt32(await check.ExecuteScalarAsync()) > 0) return Results.Conflict(new { error = "Логин уже существует." });
    using var cmd = new SqlCommand(@"INSERT INTO ms_Users(FullName,Login,Password,Phone,Email,Role,IsActive)
        VALUES(@f,@l,@p,@ph,@e,@r,@a); SELECT SCOPE_IDENTITY();", con);
    cmd.Parameters.AddWithValue("@f", req.FullName ?? "");
    cmd.Parameters.AddWithValue("@l", req.Login ?? "");
    cmd.Parameters.AddWithValue("@p", req.Password ?? "123456");
    cmd.Parameters.AddWithValue("@ph", (object?)req.Phone ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@e", (object?)req.Email ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@r", req.Role ?? "Оператор");
    cmd.Parameters.AddWithValue("@a", req.IsActive);
    var id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
    return Results.Ok(new { userId = id });
});

app.MapPut("/api/users/{id:int}", async (int id, UserDto req) =>
{
    using var con = Conn(cs);
    await con.OpenAsync();
    using var cmd = new SqlCommand(@"UPDATE ms_Users SET FullName=@f,Login=@l,Phone=@ph,Email=@e,Role=@r,IsActive=@a,
        Password = CASE WHEN @p='' OR @p IS NULL THEN Password ELSE @p END WHERE UserId=@id", con);
    cmd.Parameters.AddWithValue("@id", id);
    cmd.Parameters.AddWithValue("@f", req.FullName ?? "");
    cmd.Parameters.AddWithValue("@l", req.Login ?? "");
    cmd.Parameters.AddWithValue("@p", (object?)req.Password ?? "");
    cmd.Parameters.AddWithValue("@ph", (object?)req.Phone ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@e", (object?)req.Email ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@r", req.Role ?? "Оператор");
    cmd.Parameters.AddWithValue("@a", req.IsActive);
    var n = await cmd.ExecuteNonQueryAsync();
    return n == 0 ? Results.NotFound() : Results.Ok(new { message = "Пользователь обновлен." });
});

app.MapDelete("/api/users/{id:int}", async (int id) =>
{
    using var con = Conn(cs);
    await con.OpenAsync();
    using var cmd = new SqlCommand("DELETE FROM ms_Users WHERE UserId=@id", con);
    cmd.Parameters.AddWithValue("@id", id);
    var n = await cmd.ExecuteNonQueryAsync();
    return n == 0 ? Results.NotFound() : Results.Ok(new { message = "Пользователь удален." });
});

app.Run();

static Dictionary<string, object?> RowToDict(SqlDataReader r)
{
    var d = new Dictionary<string, object?>();
    for (int i = 0; i < r.FieldCount; i++)
        d[r.GetName(i)] = r.IsDBNull(i) ? null : r.GetValue(i);
    return d;
}

static void AddProductParams(SqlCommand cmd, ProductDto p)
{
    cmd.Parameters.AddWithValue("@pt", p.ProductType ?? "Запись");
    cmd.Parameters.AddWithValue("@title", p.Title ?? "");
    cmd.Parameters.AddWithValue("@artist", (object?)p.Artist ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@genre", (object?)p.Genre ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@sub", (object?)p.Subgenre ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@media", (object?)p.MediaType ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@year", (object?)p.ReleaseYear ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@man", (object?)p.Manufacturer ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@rp", p.RetailPrice);
    cmd.Parameters.AddWithValue("@wp", p.WholesalePrice);
    cmd.Parameters.AddWithValue("@qty", p.StockQty);
    cmd.Parameters.AddWithValue("@desc", (object?)p.Description ?? DBNull.Value);
}

record LoginRequest(string? Login, string? Password);
record RegisterRequest(string? FullName, string? Login, string? Password, string? Phone, string? Email);
record StatusRequest(string? Status);
record ProductDto(string? ProductType, string? Title, string? Artist, string? Genre, string? Subgenre, string? MediaType, int? ReleaseYear, string? Manufacturer, decimal RetailPrice, decimal WholesalePrice, int StockQty, string? Description);
record OrderItemRequest(int ProductId, int Quantity, decimal UnitPrice);
record CreateOrderRequest(int? UserId, string? CustomerName, string? Phone, string? Email, string? DeliveryMethod, string? DeliveryAddress, string? Comment, List<OrderItemRequest>? Items);
record UserDto(string? FullName, string? Login, string? Password, string? Phone, string? Email, string? Role, bool IsActive);
