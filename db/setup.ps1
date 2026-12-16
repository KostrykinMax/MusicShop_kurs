$cs = "Server=stud-mssql.sttec.yar.ru,38325;Database=user45_db;User Id=user45_db;Password=user45;TrustServerCertificate=True;Encrypt=False;"
$c = New-Object System.Data.SqlClient.SqlConnection $cs
$c.Open()
$cmd = $c.CreateCommand()
$cmd.CommandText = @"
IF OBJECT_ID('dbo.ms_OrderItems', 'U') IS NOT NULL DROP TABLE dbo.ms_OrderItems;
IF OBJECT_ID('dbo.ms_Orders', 'U') IS NOT NULL DROP TABLE dbo.ms_Orders;
IF OBJECT_ID('dbo.ms_Products', 'U') IS NOT NULL DROP TABLE dbo.ms_Products;
IF OBJECT_ID('dbo.ms_Users', 'U') IS NOT NULL DROP TABLE dbo.ms_Users;

CREATE TABLE dbo.ms_Users (
    UserId INT IDENTITY(1,1) PRIMARY KEY,
    FullName NVARCHAR(150) NOT NULL,
    Login NVARCHAR(50) NOT NULL UNIQUE,
    Password NVARCHAR(100) NOT NULL,
    Phone NVARCHAR(30) NULL,
    Email NVARCHAR(100) NULL,
    Role NVARCHAR(20) NOT NULL,
    IsActive BIT NOT NULL DEFAULT 1
);

CREATE TABLE dbo.ms_Products (
    ProductId INT IDENTITY(1,1) PRIMARY KEY,
    ProductType NVARCHAR(30) NOT NULL,
    Title NVARCHAR(200) NOT NULL,
    Artist NVARCHAR(200) NULL,
    Genre NVARCHAR(100) NULL,
    Subgenre NVARCHAR(100) NULL,
    MediaType NVARCHAR(50) NULL,
    ReleaseYear INT NULL,
    Manufacturer NVARCHAR(150) NULL,
    RetailPrice DECIMAL(10,2) NOT NULL,
    WholesalePrice DECIMAL(10,2) NOT NULL,
    StockQty INT NOT NULL DEFAULT 0,
    Description NVARCHAR(500) NULL,
    IsActive BIT NOT NULL DEFAULT 1
);

CREATE TABLE dbo.ms_Orders (
    OrderId INT IDENTITY(1,1) PRIMARY KEY,
    OrderNumber NVARCHAR(20) NOT NULL UNIQUE,
    UserId INT NULL FOREIGN KEY REFERENCES dbo.ms_Users(UserId),
    CustomerName NVARCHAR(150) NOT NULL,
    Phone NVARCHAR(30) NOT NULL,
    Email NVARCHAR(100) NULL,
    DeliveryMethod NVARCHAR(50) NOT NULL,
    DeliveryAddress NVARCHAR(300) NULL,
    Status NVARCHAR(30) NOT NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    Comment NVARCHAR(500) NULL
);

CREATE TABLE dbo.ms_OrderItems (
    OrderItemId INT IDENTITY(1,1) PRIMARY KEY,
    OrderId INT NOT NULL FOREIGN KEY REFERENCES dbo.ms_Orders(OrderId) ON DELETE CASCADE,
    ProductId INT NOT NULL FOREIGN KEY REFERENCES dbo.ms_Products(ProductId),
    Quantity INT NOT NULL,
    UnitPrice DECIMAL(10,2) NOT NULL
);
"@
$cmd.ExecuteNonQuery() | Out-Null

$ins = $c.CreateCommand()
$ins.CommandText = @"
INSERT INTO dbo.ms_Users (FullName, Login, Password, Phone, Email, Role, IsActive) VALUES
(N'Иванов Петр Сергеевич', N'admin', N'admin123', N'+7 (900) 111-22-33', N'admin@musicshop.ru', N'Администратор', 1),
(N'Смирнова Анна Олеговна', N'operator', N'operator123', N'+7 (900) 222-33-44', N'operator@musicshop.ru', N'Оператор', 1),
(N'Кузнецов Максим Игоревич', N'client', N'client123', N'+7 (900) 333-44-55', N'client@mail.ru', N'Клиент', 1),
(N'Петрова Елена Викторовна', N'elena', N'elena123', N'+7 (900) 444-55-66', N'elena@mail.ru', N'Клиент', 1);

INSERT INTO dbo.ms_Products (ProductType, Title, Artist, Genre, Subgenre, MediaType, ReleaseYear, Manufacturer, RetailPrice, WholesalePrice, StockQty, Description, IsActive) VALUES
(N'Запись', N'Thriller', N'Michael Jackson', N'Поп', N'Данс-поп', N'Винил', 1982, N'Epic Records', 2990.00, 1700.00, 8, N'Классический альбом Майкла Джексона', 1),
(N'Запись', N'Back in Black', N'AC/DC', N'Рок', N'Хард-рок', N'CD', 1980, N'Atlantic Records', 1490.00, 800.00, 12, N'Один из самых известных рок-альбомов', 1),
(N'Запись', N'The Dark Side of the Moon', N'Pink Floyd', N'Рок', N'Прогрессивный рок', N'Винил', 1973, N'Harvest Records', 3490.00, 2100.00, 3, N'Культовый альбом Pink Floyd', 1),
(N'Запись', N'Kind of Blue', N'Miles Davis', N'Джаз', N'Модальный джаз', N'CD', 1959, N'Columbia Records', 1290.00, 700.00, 5, N'Легендарный джазовый альбом', 1),
(N'Запись', N'Nevermind', N'Nirvana', N'Рок', N'Гранж', N'Кассета', 1991, N'DGC Records', 990.00, 500.00, 0, N'Альбом, изменивший рок-музыку 90-х', 1),
(N'Запись', N'Random Access Memories', N'Daft Punk', N'Электронная', N'Французский хаус', N'Винил', 2013, N'Columbia Records', 3290.00, 1900.00, 6, N'Альбом с хитом Get Lucky', 1),
(N'Оборудование', N'AT-LP60X', N'Audio-Technica', NULL, NULL, NULL, 2019, N'Audio-Technica', 15990.00, 11000.00, 4, N'Проигрыватель виниловых пластинок', 1),
(N'Оборудование', N'Scarlett Solo 3rd Gen', N'Focusrite', NULL, NULL, NULL, 2019, N'Focusrite', 13990.00, 9800.00, 7, N'Аудиоинтерфейс USB', 1),
(N'Оборудование', N'HD 280 Pro', N'Sennheiser', NULL, NULL, NULL, 2003, N'Sennheiser', 9990.00, 6500.00, 10, N'Студийные наушники закрытого типа', 1),
(N'Оборудование', N'SM58', N'Shure', NULL, NULL, NULL, 1966, N'Shure', 11990.00, 8200.00, 2, N'Динамический вокальный микрофон', 1),
(N'Оборудование', N'Yamaha P-45', N'Yamaha', NULL, NULL, NULL, 2015, N'Yamaha', 49990.00, 39000.00, 1, N'Цифровое пианино', 1);

INSERT INTO dbo.ms_Orders (OrderNumber, UserId, CustomerName, Phone, Email, DeliveryMethod, DeliveryAddress, Status, CreatedAt, Comment) VALUES
(N'ORD-0001', 3, N'Кузнецов Максим Игоревич', N'+7 (900) 333-44-55', N'client@mail.ru', N'Курьер', N'г. Ярославль, ул. Свободы, д. 10, кв. 5', N'Выполнен', '2026-03-01 10:30:00', N'Позвонить за час до доставки'),
(N'ORD-0002', 4, N'Петрова Елена Викторовна', N'+7 (900) 444-55-66', N'elena@mail.ru', N'Самовывоз', NULL, N'В обработке', '2026-03-05 14:15:00', NULL),
(N'ORD-0003', NULL, N'Сидоров Алексей Павлович', N'+7 (900) 555-66-77', N'sidorov@mail.ru', N'Почта', N'г. Ярославль, ул. Ленина, д. 25, кв. 12', N'Ожидает поступления', '2026-03-10 09:00:00', N'Заказ на отсутствующий товар');

INSERT INTO dbo.ms_OrderItems (OrderId, ProductId, Quantity, UnitPrice) VALUES
(1, 1, 1, 2990.00),
(1, 9, 1, 9990.00),
(2, 7, 1, 15990.00),
(2, 2, 2, 1490.00),
(3, 5, 1, 990.00),
(3, 10, 1, 11990.00);
"@
$ins.ExecuteNonQuery() | Out-Null
$c.Close()
"db ok"
