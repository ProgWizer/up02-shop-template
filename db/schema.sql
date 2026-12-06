-- Общая схема магазинов. Выполнять в выбранной пустой базе.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
CREATE TABLE Roles(Id int PRIMARY KEY, Name nvarchar(60) NOT NULL UNIQUE);
CREATE TABLE Users(Id int IDENTITY PRIMARY KEY, RoleId int NOT NULL REFERENCES Roles(Id),
 FullName nvarchar(200) NOT NULL, Login nvarchar(120) NOT NULL UNIQUE,
 PasswordHash varchar(100) NOT NULL, PasswordSalt varchar(100) NOT NULL);
CREATE TABLE Categories(Id int IDENTITY PRIMARY KEY, Name nvarchar(200) NOT NULL UNIQUE);
CREATE TABLE Manufacturers(Id int IDENTITY PRIMARY KEY, Name nvarchar(200) NOT NULL UNIQUE);
CREATE TABLE Suppliers(Id int IDENTITY PRIMARY KEY, Name nvarchar(200) NOT NULL UNIQUE);
CREATE TABLE Units(Id int IDENTITY PRIMARY KEY, Name nvarchar(40) NOT NULL UNIQUE);
CREATE TABLE Products(Id int IDENTITY PRIMARY KEY, Article nvarchar(40) NOT NULL UNIQUE,
 Name nvarchar(400) NOT NULL, Description nvarchar(max) NOT NULL,
 CategoryId int NOT NULL REFERENCES Categories(Id), ManufacturerId int NOT NULL REFERENCES Manufacturers(Id),
 SupplierId int NOT NULL REFERENCES Suppliers(Id), UnitId int NOT NULL REFERENCES Units(Id),
 Price decimal(12,2) NOT NULL CHECK(Price>=0), Quantity int NOT NULL CHECK(Quantity>=0),
 Discount decimal(5,2) NOT NULL CHECK(Discount BETWEEN 0 AND 100), ImagePath nvarchar(400) NULL);
CREATE TABLE PickupPoints(Id int IDENTITY PRIMARY KEY, Address nvarchar(400) NOT NULL);
CREATE TABLE OrderStatuses(Id int IDENTITY PRIMARY KEY, Name nvarchar(60) NOT NULL UNIQUE);
CREATE TABLE Orders(Id int IDENTITY PRIMARY KEY, CustomerId int NOT NULL REFERENCES Users(Id),
 PickupPointId int NOT NULL REFERENCES PickupPoints(Id), StatusId int NOT NULL REFERENCES OrderStatuses(Id),
 OrderedAt date NOT NULL, DeliveryAt date NOT NULL, PickupCode nvarchar(20) NOT NULL,
 CONSTRAINT CK_OrderDates CHECK(DeliveryAt>=OrderedAt));
CREATE TABLE OrderItems(OrderId int NOT NULL REFERENCES Orders(Id) ON DELETE CASCADE,
 ProductId int NOT NULL REFERENCES Products(Id), Quantity int NOT NULL CHECK(Quantity>0),
 CONSTRAINT PK_OrderItems PRIMARY KEY(OrderId,ProductId));
CREATE INDEX IX_Products_Category ON Products(CategoryId);
CREATE INDEX IX_Products_Manufacturer ON Products(ManufacturerId);
CREATE INDEX IX_Products_Supplier ON Products(SupplierId);
CREATE INDEX IX_OrderItems_Product ON OrderItems(ProductId);
CREATE INDEX IX_Orders_Customer ON Orders(CustomerId);
COMMIT;
