IF DB_ID(N'WebBanDoCongNgheDb') IS NULL
BEGIN
    CREATE DATABASE WebBanDoCongNgheDb;
END
GO

USE WebBanDoCongNgheDb;
GO

IF OBJECT_ID(N'dbo.InventoryTransactions', N'U') IS NOT NULL DROP TABLE dbo.InventoryTransactions;
IF OBJECT_ID(N'dbo.CartItems', N'U') IS NOT NULL DROP TABLE dbo.CartItems;
IF OBJECT_ID(N'dbo.OrderItems', N'U') IS NOT NULL DROP TABLE dbo.OrderItems;
IF OBJECT_ID(N'dbo.Orders', N'U') IS NOT NULL DROP TABLE dbo.Orders;
IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL DROP TABLE dbo.Users;
IF OBJECT_ID(N'dbo.Categories', N'U') IS NOT NULL DROP TABLE dbo.Categories;
IF OBJECT_ID(N'dbo.Products', N'U') IS NOT NULL DROP TABLE dbo.Products;
GO

CREATE TABLE dbo.Categories
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL UNIQUE,
    Description NVARCHAR(300) NULL,
    CreatedAtUtc DATETIME2 NOT NULL
);
GO

CREATE TABLE dbo.Products
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(200) NOT NULL,
    Brand NVARCHAR(120) NOT NULL,
    CategoryId INT NOT NULL,
    Description NVARCHAR(2000) NOT NULL,
    Price DECIMAL(18,2) NOT NULL,
    ImageUrl NVARCHAR(MAX) NOT NULL,
    StockQuantity INT NOT NULL,
    IsFeatured BIT NOT NULL,
    CreatedAtUtc DATETIME2 NOT NULL,
    CONSTRAINT FK_Products_Categories FOREIGN KEY (CategoryId) REFERENCES dbo.Categories(Id)
);
GO

CREATE TABLE dbo.Users
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    UserName NVARCHAR(50) NOT NULL UNIQUE,
    FullName NVARCHAR(120) NOT NULL,
    Email NVARCHAR(150) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(MAX) NOT NULL,
    Role NVARCHAR(20) NOT NULL,
    IsLocked BIT NOT NULL,
    CreatedAtUtc DATETIME2 NOT NULL
);
GO

CREATE TABLE dbo.Orders
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    OrderNumber NVARCHAR(30) NOT NULL UNIQUE,
    UserId INT NOT NULL,
    CustomerName NVARCHAR(120) NOT NULL,
    PhoneNumber NVARCHAR(20) NOT NULL,
    ShippingAddress NVARCHAR(300) NOT NULL,
    Note NVARCHAR(500) NULL,
    TotalAmount DECIMAL(18,2) NOT NULL,
    Status NVARCHAR(MAX) NOT NULL,
    CreatedAtUtc DATETIME2 NOT NULL,
    CONSTRAINT FK_Orders_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
);
GO

CREATE TABLE dbo.OrderItems
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    OrderId INT NOT NULL,
    ProductId INT NOT NULL,
    ProductName NVARCHAR(200) NOT NULL,
    UnitPrice DECIMAL(18,2) NOT NULL,
    Quantity INT NOT NULL,
    LineTotal DECIMAL(18,2) NOT NULL,
    CONSTRAINT FK_OrderItems_Orders FOREIGN KEY (OrderId) REFERENCES dbo.Orders(Id),
    CONSTRAINT FK_OrderItems_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id)
);
GO

CREATE TABLE dbo.CartItems
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    UserId INT NOT NULL,
    ProductId INT NOT NULL,
    Quantity INT NOT NULL,
    CreatedAtUtc DATETIME2 NOT NULL,
    CONSTRAINT FK_CartItems_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id),
    CONSTRAINT FK_CartItems_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id),
    CONSTRAINT UQ_CartItems_User_Product UNIQUE (UserId, ProductId)
);
GO

CREATE TABLE dbo.InventoryTransactions
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    ProductId INT NOT NULL,
    OrderId INT NULL,
    TransactionType NVARCHAR(30) NOT NULL,
    QuantityChange INT NOT NULL,
    StockBefore INT NOT NULL,
    StockAfter INT NOT NULL,
    Note NVARCHAR(250) NULL,
    CreatedBy NVARCHAR(100) NOT NULL,
    CreatedAtUtc DATETIME2 NOT NULL,
    CONSTRAINT FK_InventoryTransactions_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id),
    CONSTRAINT FK_InventoryTransactions_Orders FOREIGN KEY (OrderId) REFERENCES dbo.Orders(Id)
);
GO

SET IDENTITY_INSERT dbo.Categories ON;
INSERT INTO dbo.Categories (Id, Name, Description, CreatedAtUtc) VALUES
(1, N'Laptop', N'Danh mục laptop văn phòng và gaming.', '2026-04-01T07:30:00'),
(2, N'Điện thoại', N'Danh mục smartphone các phân khúc.', '2026-04-01T07:35:00'),
(3, N'Phụ kiện', N'Danh mục tai nghe, chuột, bàn phím và loa.', '2026-04-01T07:40:00'),
(4, N'Màn hình', N'Danh mục màn hình làm việc và gaming.', '2026-04-01T07:45:00'),
(5, N'Đồng hồ thông minh', N'Danh mục smartwatch và thiết bị đeo thông minh.', '2026-04-01T07:50:00'),
(6, N'Linh kiện', N'Danh mục SSD, RAM và linh kiện nâng cấp.', '2026-04-01T07:55:00');
SET IDENTITY_INSERT dbo.Categories OFF;
GO

SET IDENTITY_INSERT dbo.Products ON;
INSERT INTO dbo.Products (Id, Name, Brand, CategoryId, Description, Price, ImageUrl, StockQuantity, IsFeatured, CreatedAtUtc) VALUES
(1, N'Laptop Gaming ASUS ROG Strix G16', N'ASUS', 1, N'Laptop gaming hiệu năng cao, phù hợp chơi game và học tập.', 32990000, N'https://images.unsplash.com/photo-1517336714731-489689fd1ca8?auto=format&fit=crop&w=900&q=80', 15, 1, '2026-04-01T08:00:00'),
(2, N'Laptop Dell XPS 13', N'Dell', 1, N'Thiết kế mỏng nhẹ, màn hình đẹp, pin tốt.', 35990000, N'https://images.unsplash.com/photo-1496181133206-80ce9b88a853?auto=format&fit=crop&w=900&q=80', 10, 1, '2026-04-01T09:00:00'),
(3, N'MacBook Air M3', N'Apple', 1, N'Máy mỏng nhẹ, tối ưu cho lập trình và thiết kế cơ bản.', 28990000, N'https://images.unsplash.com/photo-1541807084-5c52b6b3adef?auto=format&fit=crop&w=900&q=80', 12, 1, '2026-04-01T10:00:00'),
(4, N'Lenovo Legion 5', N'Lenovo', 1, N'Laptop gaming tản nhiệt tốt, hiệu năng ổn định.', 27990000, N'https://images.unsplash.com/photo-1588872657578-7efd1f1555ed?auto=format&fit=crop&w=900&q=80', 18, 0, '2026-04-02T08:00:00'),
(5, N'HP Pavilion 15', N'HP', 1, N'Laptop văn phòng cấu hình khá, phù hợp sinh viên.', 18990000, N'https://images.unsplash.com/photo-1593642632823-8f785ba67e45?auto=format&fit=crop&w=900&q=80', 22, 0, '2026-04-02T09:00:00'),
(6, N'iPhone 15 Pro Max 256GB', N'Apple', 2, N'Điện thoại cao cấp, camera mạnh, hiệu năng cao.', 31990000, N'https://images.unsplash.com/photo-1695048133142-1a20484d2569?auto=format&fit=crop&w=900&q=80', 14, 1, '2026-04-03T08:00:00'),
(7, N'Samsung Galaxy S24 Ultra', N'Samsung', 2, N'Màn hình lớn, bút S-Pen, camera zoom tốt.', 28990000, N'https://images.unsplash.com/photo-1610945265064-0e34e5519bbf?auto=format&fit=crop&w=900&q=80', 16, 1, '2026-04-03T09:00:00'),
(8, N'Xiaomi 14', N'Xiaomi', 2, N'Flagship nhỏ gọn, hiệu năng mạnh.', 20990000, N'https://images.unsplash.com/photo-1511707171634-5f897ff02aa9?auto=format&fit=crop&w=900&q=80', 20, 0, '2026-04-03T10:00:00'),
(9, N'OPPO Reno11', N'OPPO', 2, N'Thiết kế đẹp, camera chân dung tốt.', 11990000, N'https://images.unsplash.com/photo-1512499617640-c74ae3a79d37?auto=format&fit=crop&w=900&q=80', 25, 0, '2026-04-04T08:00:00'),
(10, N'Vivo V30', N'Vivo', 2, N'Pin tốt, sạc nhanh, màn hình đẹp.', 10990000, N'https://images.unsplash.com/photo-1510557880182-3d4d3cba35a5?auto=format&fit=crop&w=900&q=80', 19, 0, '2026-04-04T09:00:00'),
(11, N'Tai nghe Sony WH-1000XM5', N'Sony', 3, N'Tai nghe chống ồn cao cấp.', 7990000, N'https://images.unsplash.com/photo-1618366712010-f4ae9c647dcb?auto=format&fit=crop&w=900&q=80', 30, 1, '2026-04-05T08:00:00'),
(12, N'AirPods Pro 2', N'Apple', 3, N'Tai nghe không dây chống ồn, kết nối tốt với iPhone.', 5990000, N'/uploads/products/c0b550d3c33e4018a2d0afa6e779a2b1.jpg', 28, 1, '2026-04-05T09:00:00'),
(13, N'Chuột Logitech MX Master 3S', N'Logitech', 3, N'Chuột văn phòng cao cấp, phù hợp làm việc.', 2490000, N'https://images.unsplash.com/photo-1527814050087-3793815479db?auto=format&fit=crop&w=900&q=80', 35, 0, '2026-04-05T10:00:00'),
(14, N'Bàn phím Keychron K8', N'Keychron', 3, N'Bàn phím cơ không dây cho dân dev.', 2290000, N'https://images.unsplash.com/photo-1511467687858-23d96c32e4ae?auto=format&fit=crop&w=900&q=80', 27, 0, '2026-04-06T08:00:00'),
(15, N'Màn hình LG UltraGear 27 inch', N'LG', 4, N'Màn hình gaming 144Hz, màu sắc tốt.', 6290000, N'https://images.unsplash.com/photo-1527443154391-507e9dc6c5cc?auto=format&fit=crop&w=900&q=80', 13, 1, '2026-04-06T09:00:00'),
(16, N'Màn hình Dell P2422H', N'Dell', 4, N'Màn hình văn phòng 24 inch Full HD.', 4290000, N'https://images.unsplash.com/photo-1522199755839-a2bacb67c546?auto=format&fit=crop&w=900&q=80', 17, 0, '2026-04-06T10:00:00'),
(17, N'Loa JBL Charge 5', N'JBL', 3, N'Loa bluetooth pin lâu, âm bass mạnh.', 3490000, N'https://images.unsplash.com/photo-1545454675-3531b543be5d?auto=format&fit=crop&w=900&q=80', 21, 0, '2026-04-07T08:00:00'),
(18, N'Apple Watch Series 9', N'Apple', 5, N'Đồng hồ thông minh theo dõi sức khỏe.', 9990000, N'https://images.unsplash.com/photo-1434494878577-86c23bcb06b9?auto=format&fit=crop&w=900&q=80', 11, 1, '2026-04-07T09:00:00'),
(19, N'Samsung Galaxy Watch6', N'Samsung', 5, N'Đồng hồ thông minh cho hệ sinh thái Android.', 6990000, N'https://images.unsplash.com/photo-1508685096489-7aacd43bd3b1?auto=format&fit=crop&w=900&q=80', 14, 0, '2026-04-07T10:00:00'),
(20, N'SSD Samsung 980 Pro 1TB', N'Samsung', 6, N'SSD NVMe tốc độ cao cho laptop và PC.', 2790000, N'https://images.unsplash.com/photo-1591488320449-011701bb6704?auto=format&fit=crop&w=900&q=80', 40, 1, '2026-04-08T08:00:00');
SET IDENTITY_INSERT dbo.Products OFF;
GO

INSERT INTO dbo.InventoryTransactions (ProductId, OrderId, TransactionType, QuantityChange, StockBefore, StockAfter, Note, CreatedBy, CreatedAtUtc)
SELECT
    Id,
    NULL,
    N'Import',
    StockQuantity,
    0,
    StockQuantity,
    N'Nhập tồn kho ban đầu',
    N'system',
    CreatedAtUtc
FROM dbo.Products
WHERE StockQuantity > 0;
GO

SET IDENTITY_INSERT dbo.Users ON;
INSERT INTO dbo.Users (Id, UserName, FullName, Email, PasswordHash, Role, IsLocked, CreatedAtUtc) VALUES
(1, N'admin', N'Nguyễn Quản Trị', N'admin@techzone.vn', N'AQAAAAIAAYagAAAAEHhewobhzjQoB3MKE6X46YptEuNzMMX7YnKQZX90aKES1na8WtZP6c5eSFaSYhBAEw==', N'Admin', 0, '2026-04-01T08:00:00'),
(2, N'user2', N'Khách Hàng 2', N'user2@techzone.vn', N'AQAAAAIAAYagAAAAEPduFFOLzXN3IzZwtv1v/l6NvUlYLrv8D76qN1MVZicwuJag0FxaCfTrdjkaCK/8Og==', N'Customer', 0, '2026-04-01T09:00:00'),
(3, N'user3', N'Khách Hàng 3', N'user3@techzone.vn', N'AQAAAAIAAYagAAAAEIJQIZjKCKS1aLNTERZ8Bvt+FMl6C4SmVudyY46P7aWLDGFLEHSnkI+INOt8eN6vBQ==', N'Customer', 0, '2026-04-01T10:00:00'),
(4, N'user4', N'Khách Hàng 4', N'user4@techzone.vn', N'AQAAAAIAAYagAAAAEKqAoMO0oCZ/vdAYxW9FlCQcojLF4D9q1YqKDJxQrYC8WK86Vn3VsJuNiAaBomJDaw==', N'Customer', 0, '2026-04-01T11:00:00'),
(5, N'user5', N'Khách Hàng 5', N'user5@techzone.vn', N'AQAAAAIAAYagAAAAEA7vFZqn+SRNWjCyikKSc43kmaPnLQe55HciaT3rpGDkJMZZyRiVZeYzJ0KgLZbdWQ==', N'Customer', 0, '2026-04-01T12:00:00'),
(6, N'user6', N'Khách Hàng 6', N'user6@techzone.vn', N'AQAAAAIAAYagAAAAEBN/dQrP/i7Y3kZ3paYT/viyhajmZYbJoAqik0mI9VOH3XtPxATGwmdKjkeJnBXrdA==', N'Customer', 0, '2026-04-01T13:00:00'),
(7, N'user7', N'Khách Hàng 7', N'user7@techzone.vn', N'AQAAAAIAAYagAAAAEM1vTWk0R7zVKJOp52DvVPU2+mezJPqmn7k0h6pfubXq/FVySowRgBRBOZ2O3TIhAg==', N'Customer', 0, '2026-04-01T14:00:00'),
(8, N'user8', N'Khách Hàng 8', N'user8@techzone.vn', N'AQAAAAIAAYagAAAAEAtWKH8Co56bpocb2A6eOqbc8okyLgyVbc9J3/dIFfIUZVx5JmGapIPdwa09q/FNKg==', N'Customer', 0, '2026-04-01T15:00:00'),
(9, N'user9', N'Khách Hàng 9', N'user9@techzone.vn', N'AQAAAAIAAYagAAAAEIPhLZN1XGhlkLxyWq8NOUq1r3OvCqOGu4ZYi9YbuNQns1+XxiwSh+m1wKZQ+nAo6A==', N'Customer', 0, '2026-04-01T16:00:00'),
(10, N'user10', N'Khách Hàng 10', N'user10@techzone.vn', N'AQAAAAIAAYagAAAAEMziThAccG6ppkrYaxoQOf8ykWaNzJvOOg9uxVC42a9BK++GV4FZurrZ0sNT997DyQ==', N'Customer', 0, '2026-04-01T17:00:00'),
(11, N'user11', N'Khách Hàng 11', N'user11@techzone.vn', N'AQAAAAIAAYagAAAAEHkym+zeiH2BcmFty3F5dXe5tb6FchqX2Zyd768ximoaPLrLCxAkGDUdDHbEj0mU7Q==', N'Customer', 0, '2026-04-02T08:00:00'),
(12, N'user12', N'Khách Hàng 12', N'user12@techzone.vn', N'AQAAAAIAAYagAAAAECNovjNnazYWme9iyL5KnaXk8Q3H0m1Qnxdkp7l5Bn6kq+Jf9mo2kmAme0e6G2UNiA==', N'Customer', 0, '2026-04-02T09:00:00'),
(13, N'user13', N'Khách Hàng 13', N'user13@techzone.vn', N'AQAAAAIAAYagAAAAEP+uDPR+Jgew6chzr8uIJ4R0dfX1QvYHQMZTUAzMEEwu0jFGcquIDVr9UT7KXKVsGQ==', N'Customer', 0, '2026-04-02T10:00:00'),
(14, N'user14', N'Khách Hàng 14', N'user14@techzone.vn', N'AQAAAAIAAYagAAAAEBYeFkM3v7JrE6k3r/hAV3jVo+8ZxQBTfUprRYuuTKE8vddHJ7lO4Z5r1IQeuxa9vg==', N'Customer', 0, '2026-04-02T11:00:00'),
(15, N'user15', N'Khách Hàng 15', N'user15@techzone.vn', N'AQAAAAIAAYagAAAAEBhmdnFKXqMLWE7ZQuZt7SUpcQux8+W1MMF82Dm4hV5pQIG8FIvvfNN85uo0xNGfpA==', N'Customer', 0, '2026-04-02T12:00:00'),
(16, N'user16', N'Khách Hàng 16', N'user16@techzone.vn', N'AQAAAAIAAYagAAAAEFIfgmZpbSiCXrocBNet1EB/9d1+DBI0w3wvW+c+9qud5Y2B0NizL+8q7t+WjfuqhA==', N'Customer', 0, '2026-04-02T13:00:00'),
(17, N'user17', N'Khách Hàng 17', N'user17@techzone.vn', N'AQAAAAIAAYagAAAAEJJiMNLnKX2zqOYXsUM1WMV/x2BtE8COoKW2XDiRyoRz/IcL5NC0/3vps3bjNpbhhA==', N'Customer', 0, '2026-04-02T14:00:00'),
(18, N'user18', N'Khách Hàng 18', N'user18@techzone.vn', N'AQAAAAIAAYagAAAAEJX8ryohSJUgNwUvkTk6DpEApImuErol4Z9vk7rUBBcJt6tMYj0aLvNip2dDnkW2LQ==', N'Customer', 0, '2026-04-02T15:00:00'),
(19, N'user19', N'Khách Hàng 19', N'user19@techzone.vn', N'AQAAAAIAAYagAAAAELpS6+FR5MpCNBl0+66CLkVMclNo3+n9+NcKm4s5MOZpLljgXp0s7zKD8ATJpm98xw==', N'Customer', 0, '2026-04-02T16:00:00'),
(20, N'user20', N'Khách Hàng 20', N'user20@techzone.vn', N'AQAAAAIAAYagAAAAEPxtqXN6h1GXSfRY6ThIefG10kh7kSLcBwYFh7w94sN8lolvDPpWn/zpPZkcCChIEw==', N'Customer', 0, '2026-04-02T17:00:00');
SET IDENTITY_INSERT dbo.Users OFF;
GO

SET IDENTITY_INSERT dbo.Orders ON;
INSERT INTO dbo.Orders (Id, OrderNumber, UserId, CustomerName, PhoneNumber, ShippingAddress, Note, TotalAmount, Status, CreatedAtUtc) VALUES
(1, N'DH202604210001', 1, N'Nguyễn Quản Trị', N'0901000001', N'12 Lê Lợi, Quận 1, TP.HCM', N'Giao giờ hành chính', 32990000, N'Completed', '2026-04-10T08:00:00'),
(2, N'DH202604210002', 2, N'Khách Hàng 2', N'0901000002', N'25 Nguyễn Trãi, Quận 5, TP.HCM', NULL, 35990000, N'Pending', '2026-04-10T09:00:00'),
(3, N'DH202604210003', 3, N'Khách Hàng 3', N'0901000003', N'44 Hai Bà Trưng, Quận 3, TP.HCM', NULL, 28990000, N'Processing', '2026-04-10T10:00:00'),
(4, N'DH202604210004', 4, N'Khách Hàng 4', N'0901000004', N'89 Trần Hưng Đạo, Quận 1, TP.HCM', NULL, 27990000, N'Completed', '2026-04-10T11:00:00'),
(5, N'DH202604210005', 5, N'Khách Hàng 5', N'0901000005', N'10 Điện Biên Phủ, Bình Thạnh, TP.HCM', NULL, 18990000, N'Cancelled', '2026-04-10T12:00:00'),
(6, N'DH202604210006', 6, N'Khách Hàng 6', N'0901000006', N'75 Phan Xích Long, Phú Nhuận, TP.HCM', NULL, 31990000, N'Completed', '2026-04-10T13:00:00'),
(7, N'DH202604210007', 7, N'Khách Hàng 7', N'0901000007', N'16 Cộng Hòa, Tân Bình, TP.HCM', NULL, 28990000, N'Pending', '2026-04-10T14:00:00'),
(8, N'DH202604210008', 8, N'Khách Hàng 8', N'0901000008', N'140 Quang Trung, Gò Vấp, TP.HCM', NULL, 20990000, N'Processing', '2026-04-10T15:00:00'),
(9, N'DH202604210009', 9, N'Khách Hàng 9', N'0901000009', N'220 Kha Vạn Cân, Thủ Đức, TP.HCM', NULL, 11990000, N'Completed', '2026-04-10T16:00:00'),
(10, N'DH202604210010', 10, N'Khách Hàng 10', N'0901000010', N'35 Võ Văn Ngân, Thủ Đức, TP.HCM', NULL, 10990000, N'Pending', '2026-04-10T17:00:00'),
(11, N'DH202604210011', 11, N'Khách Hàng 11', N'0901000011', N'17 Nguyễn Oanh, Gò Vấp, TP.HCM', NULL, 7990000, N'Completed', '2026-04-11T08:00:00'),
(12, N'DH202604210012', 12, N'Khách Hàng 12', N'0901000012', N'51 Lê Văn Sỹ, Phú Nhuận, TP.HCM', NULL, 5990000, N'Processing', '2026-04-11T09:00:00'),
(13, N'DH202604210013', 13, N'Khách Hàng 13', N'0901000013', N'88 Nguyễn Thị Minh Khai, Quận 3, TP.HCM', NULL, 2490000, N'Completed', '2026-04-11T10:00:00'),
(14, N'DH202604210014', 14, N'Khách Hàng 14', N'0901000014', N'93 Lý Thường Kiệt, Quận 10, TP.HCM', NULL, 2290000, N'Pending', '2026-04-11T11:00:00'),
(15, N'DH202604210015', 15, N'Khách Hàng 15', N'0901000015', N'11 Thành Thái, Quận 10, TP.HCM', NULL, 6290000, N'Completed', '2026-04-11T12:00:00'),
(16, N'DH202604210016', 16, N'Khách Hàng 16', N'0901000016', N'72 Nguyễn Văn Cừ, Quận 5, TP.HCM', NULL, 4290000, N'Completed', '2026-04-11T13:00:00'),
(17, N'DH202604210017', 17, N'Khách Hàng 17', N'0901000017', N'19 Hùng Vương, Quận 5, TP.HCM', NULL, 3490000, N'Processing', '2026-04-11T14:00:00'),
(18, N'DH202604210018', 18, N'Khách Hàng 18', N'0901000018', N'6 Pasteur, Quận 1, TP.HCM', NULL, 9990000, N'Pending', '2026-04-11T15:00:00'),
(19, N'DH202604210019', 19, N'Khách Hàng 19', N'0901000019', N'123 Nguyễn Huệ, Quận 1, TP.HCM', NULL, 6990000, N'Completed', '2026-04-11T16:00:00'),
(20, N'DH202604210020', 20, N'Khách Hàng 20', N'0901000020', N'99 Hoàng Văn Thụ, Phú Nhuận, TP.HCM', NULL, 2790000, N'Pending', '2026-04-11T17:00:00');
SET IDENTITY_INSERT dbo.Orders OFF;
GO

SET IDENTITY_INSERT dbo.OrderItems ON;
INSERT INTO dbo.OrderItems (Id, OrderId, ProductId, ProductName, UnitPrice, Quantity, LineTotal) VALUES
(1, 1, 1, N'Laptop Gaming ASUS ROG Strix G16', 32990000, 1, 32990000),
(2, 2, 2, N'Laptop Dell XPS 13', 35990000, 1, 35990000),
(3, 3, 3, N'MacBook Air M3', 28990000, 1, 28990000),
(4, 4, 4, N'Lenovo Legion 5', 27990000, 1, 27990000),
(5, 5, 5, N'HP Pavilion 15', 18990000, 1, 18990000),
(6, 6, 6, N'iPhone 15 Pro Max 256GB', 31990000, 1, 31990000),
(7, 7, 7, N'Samsung Galaxy S24 Ultra', 28990000, 1, 28990000),
(8, 8, 8, N'Xiaomi 14', 20990000, 1, 20990000),
(9, 9, 9, N'OPPO Reno11', 11990000, 1, 11990000),
(10, 10, 10, N'Vivo V30', 10990000, 1, 10990000),
(11, 11, 11, N'Tai nghe Sony WH-1000XM5', 7990000, 1, 7990000),
(12, 12, 12, N'AirPods Pro 2', 5990000, 1, 5990000),
(13, 13, 13, N'Chuột Logitech MX Master 3S', 2490000, 1, 2490000),
(14, 14, 14, N'Bàn phím Keychron K8', 2290000, 1, 2290000),
(15, 15, 15, N'Màn hình LG UltraGear 27 inch', 6290000, 1, 6290000),
(16, 16, 16, N'Màn hình Dell P2422H', 4290000, 1, 4290000),
(17, 17, 17, N'Loa JBL Charge 5', 3490000, 1, 3490000),
(18, 18, 18, N'Apple Watch Series 9', 9990000, 1, 9990000),
(19, 19, 19, N'Samsung Galaxy Watch6', 6990000, 1, 6990000),
(20, 20, 20, N'SSD Samsung 980 Pro 1TB', 2790000, 1, 2790000);
SET IDENTITY_INSERT dbo.OrderItems OFF;
GO

SET IDENTITY_INSERT dbo.CartItems ON;
INSERT INTO dbo.CartItems (Id, UserId, ProductId, Quantity, CreatedAtUtc) VALUES
(1, 1, 11, 1, '2026-04-20T08:00:00'),
(2, 2, 12, 1, '2026-04-20T08:10:00'),
(3, 3, 13, 2, '2026-04-20T08:20:00'),
(4, 4, 14, 1, '2026-04-20T08:30:00'),
(5, 5, 15, 1, '2026-04-20T08:40:00'),
(6, 6, 16, 1, '2026-04-20T08:50:00'),
(7, 7, 17, 2, '2026-04-20T09:00:00'),
(8, 8, 18, 1, '2026-04-20T09:10:00'),
(9, 9, 19, 1, '2026-04-20T09:20:00'),
(10, 10, 20, 1, '2026-04-20T09:30:00'),
(11, 11, 1, 1, '2026-04-20T09:40:00'),
(12, 12, 2, 1, '2026-04-20T09:50:00'),
(13, 13, 3, 1, '2026-04-20T10:00:00'),
(14, 14, 4, 1, '2026-04-20T10:10:00'),
(15, 15, 5, 2, '2026-04-20T10:20:00'),
(16, 16, 6, 1, '2026-04-20T10:30:00'),
(17, 17, 7, 1, '2026-04-20T10:40:00'),
(18, 18, 8, 1, '2026-04-20T10:50:00'),
(19, 19, 9, 2, '2026-04-20T11:00:00'),
(20, 20, 10, 1, '2026-04-20T11:10:00');
SET IDENTITY_INSERT dbo.CartItems OFF;
GO
