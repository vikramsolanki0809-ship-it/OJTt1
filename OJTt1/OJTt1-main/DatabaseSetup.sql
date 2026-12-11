IF DB_ID(N'ProductDB') IS NULL
BEGIN
    EXEC(N'CREATE DATABASE ProductDB;');
END;
GO

USE ProductDB;
GO

IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Categories
    (
        CategoryId INT IDENTITY(1,1) NOT NULL,
        CategoryName NVARCHAR(100) NOT NULL,
        Description NVARCHAR(500) NULL,
        CONSTRAINT PK_Categories PRIMARY KEY (CategoryId),
        CONSTRAINT UQ_Categories_CategoryName UNIQUE (CategoryName),
        CONSTRAINT CK_Categories_CategoryName_NotEmpty
            CHECK (LEN(LTRIM(RTRIM(CategoryName))) > 0)
    );
END;
GO

IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Products
    (
        ProductId INT IDENTITY(1,1) NOT NULL,
        ProductName NVARCHAR(150) NOT NULL,
        Price DECIMAL(10,2) NOT NULL,
        StockQuantity INT NOT NULL,
        CategoryId INT NOT NULL,
        CONSTRAINT PK_Products PRIMARY KEY (ProductId),
        CONSTRAINT UQ_Products_ProductName UNIQUE (ProductName),
        CONSTRAINT CK_Products_ProductName_NotEmpty
            CHECK (LEN(LTRIM(RTRIM(ProductName))) > 0),
        CONSTRAINT CK_Products_Price_NonNegative CHECK (Price >= 0),
        CONSTRAINT CK_Products_StockQuantity_NonNegative CHECK (StockQuantity >= 0),
        CONSTRAINT FK_Products_Categories
            FOREIGN KEY (CategoryId) REFERENCES dbo.Categories (CategoryId)
    );
END;
GO

IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Orders
    (
        OrderId INT IDENTITY(1,1) NOT NULL,
        OrderDate DATETIME2(0) NOT NULL
            CONSTRAINT DF_Orders_OrderDate DEFAULT (SYSUTCDATETIME()),
        CustomerName NVARCHAR(200) NOT NULL,
        TotalAmount DECIMAL(18,2) NOT NULL
            CONSTRAINT DF_Orders_TotalAmount DEFAULT (0),
        CONSTRAINT PK_Orders PRIMARY KEY (OrderId),
        CONSTRAINT CK_Orders_CustomerName_NotEmpty
            CHECK (LEN(LTRIM(RTRIM(CustomerName))) > 0),
        CONSTRAINT CK_Orders_TotalAmount_NonNegative CHECK (TotalAmount >= 0)
    );
END;
GO

IF OBJECT_ID(N'dbo.OrderItems', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OrderItems
    (
        OrderItemId INT IDENTITY(1,1) NOT NULL,
        OrderId INT NOT NULL,
        ProductId INT NOT NULL,
        Quantity INT NOT NULL,
        UnitPrice DECIMAL(10,2) NOT NULL,
        CONSTRAINT PK_OrderItems PRIMARY KEY (OrderItemId),
        CONSTRAINT UQ_OrderItems_Order_Product UNIQUE (OrderId, ProductId),
        CONSTRAINT CK_OrderItems_Quantity_Positive CHECK (Quantity > 0),
        CONSTRAINT CK_OrderItems_UnitPrice_NonNegative CHECK (UnitPrice >= 0),
        CONSTRAINT FK_OrderItems_Orders
            FOREIGN KEY (OrderId) REFERENCES dbo.Orders (OrderId),
        CONSTRAINT FK_OrderItems_Products
            FOREIGN KEY (ProductId) REFERENCES dbo.Products (ProductId)
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_Products_CategoryId'
      AND object_id = OBJECT_ID(N'dbo.Products')
)
BEGIN
    CREATE INDEX IX_Products_CategoryId ON dbo.Products (CategoryId);
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_Orders_OrderDate'
      AND object_id = OBJECT_ID(N'dbo.Orders')
)
BEGIN
    CREATE INDEX IX_Orders_OrderDate ON dbo.Orders (OrderDate);
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_OrderItems_ProductId'
      AND object_id = OBJECT_ID(N'dbo.OrderItems')
)
BEGIN
    CREATE INDEX IX_OrderItems_ProductId ON dbo.OrderItems (ProductId);
END;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE CategoryName = N'Electronics')
    INSERT INTO dbo.Categories (CategoryName, Description)
    VALUES (N'Electronics', N'Electronic devices and accessories.');

IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE CategoryName = N'Books')
    INSERT INTO dbo.Categories (CategoryName, Description)
    VALUES (N'Books', N'Printed and digital reading materials.');

IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE CategoryName = N'Home & Kitchen')
    INSERT INTO dbo.Categories (CategoryName, Description)
    VALUES (N'Home & Kitchen', N'Useful products for home and kitchen.');

IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE CategoryName = N'Clothing')
    INSERT INTO dbo.Categories (CategoryName, Description)
    VALUES (N'Clothing', N'Everyday clothing and accessories.');

IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE CategoryName = N'Sports')
    INSERT INTO dbo.Categories (CategoryName, Description)
    VALUES (N'Sports', N'Sports, fitness, and outdoor equipment.');
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE ProductName = N'Wireless Mouse')
    INSERT INTO dbo.Products (ProductName, Price, StockQuantity, CategoryId)
    SELECT N'Wireless Mouse', 24.99, 50, CategoryId
    FROM dbo.Categories WHERE CategoryName = N'Electronics';

IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE ProductName = N'USB-C Hub')
    INSERT INTO dbo.Products (ProductName, Price, StockQuantity, CategoryId)
    SELECT N'USB-C Hub', 39.50, 25, CategoryId
    FROM dbo.Categories WHERE CategoryName = N'Electronics';

IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE ProductName = N'Bluetooth Headphones')
    INSERT INTO dbo.Products (ProductName, Price, StockQuantity, CategoryId)
    SELECT N'Bluetooth Headphones', 79.00, 20, CategoryId
    FROM dbo.Categories WHERE CategoryName = N'Electronics';

IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE ProductName = N'Practical C# Guide')
    INSERT INTO dbo.Products (ProductName, Price, StockQuantity, CategoryId)
    SELECT N'Practical C# Guide', 34.95, 30, CategoryId
    FROM dbo.Categories WHERE CategoryName = N'Books';

IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE ProductName = N'SQL Server Basics')
    INSERT INTO dbo.Products (ProductName, Price, StockQuantity, CategoryId)
    SELECT N'SQL Server Basics', 29.99, 18, CategoryId
    FROM dbo.Categories WHERE CategoryName = N'Books';

IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE ProductName = N'Insulated Water Bottle')
    INSERT INTO dbo.Products (ProductName, Price, StockQuantity, CategoryId)
    SELECT N'Insulated Water Bottle', 18.75, 40, CategoryId
    FROM dbo.Categories WHERE CategoryName = N'Home & Kitchen';

IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE ProductName = N'Ceramic Mug Set')
    INSERT INTO dbo.Products (ProductName, Price, StockQuantity, CategoryId)
    SELECT N'Ceramic Mug Set', 22.00, 15, CategoryId
    FROM dbo.Categories WHERE CategoryName = N'Home & Kitchen';

IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE ProductName = N'Everyday Backpack')
    INSERT INTO dbo.Products (ProductName, Price, StockQuantity, CategoryId)
    SELECT N'Everyday Backpack', 45.00, 22, CategoryId
    FROM dbo.Categories WHERE CategoryName = N'Clothing';

IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE ProductName = N'Yoga Mat')
    INSERT INTO dbo.Products (ProductName, Price, StockQuantity, CategoryId)
    SELECT N'Yoga Mat', 27.50, 16, CategoryId
    FROM dbo.Categories WHERE CategoryName = N'Sports';

IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE ProductName = N'Resistance Bands Set')
    INSERT INTO dbo.Products (ProductName, Price, StockQuantity, CategoryId)
    SELECT N'Resistance Bands Set', 16.99, 35, CategoryId
    FROM dbo.Categories WHERE CategoryName = N'Sports';
GO

IF TYPE_ID(N'dbo.OrderItemInputType') IS NULL
BEGIN
    EXEC(N'
        CREATE TYPE dbo.OrderItemInputType AS TABLE
        (
            ProductId INT NOT NULL PRIMARY KEY,
            Quantity INT NOT NULL CHECK (Quantity > 0)
        );');
END;
GO

CREATE OR ALTER PROCEDURE dbo.PlaceOrder
    @CustomerName NVARCHAR(200),
    @Items dbo.OrderItemInputType READONLY,
    @OrderId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NULLIF(LTRIM(RTRIM(@CustomerName)), N'') IS NULL
        THROW 50001, 'Customer name is required.', 1;

    IF NOT EXISTS (SELECT 1 FROM @Items)
        THROW 50002, 'An order must contain at least one item.', 1;

    DECLARE @RequestedItemCount INT = (SELECT COUNT(*) FROM @Items);
    DECLARE @PricedItems TABLE
    (
        ProductId INT NOT NULL,
        Quantity INT NOT NULL,
        UnitPrice DECIMAL(10,2) NOT NULL
    );

    SET @OrderId = NULL;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE product
        SET StockQuantity = product.StockQuantity - item.Quantity
        OUTPUT inserted.ProductId, item.Quantity, inserted.Price
            INTO @PricedItems (ProductId, Quantity, UnitPrice)
        FROM dbo.Products AS product
        INNER JOIN @Items AS item ON item.ProductId = product.ProductId
        WHERE product.StockQuantity >= item.Quantity;

        IF (SELECT COUNT(*) FROM @PricedItems) <> @RequestedItemCount
            THROW 50003, 'A product does not exist or does not have enough stock.', 1;

        DECLARE @TotalAmount DECIMAL(18,2);

        SELECT @TotalAmount = SUM(CONVERT(DECIMAL(18,2), Quantity) * UnitPrice)
        FROM @PricedItems;

        INSERT INTO dbo.Orders (CustomerName, TotalAmount)
        VALUES (@CustomerName, @TotalAmount);

        SET @OrderId = CONVERT(INT, SCOPE_IDENTITY());

        INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity, UnitPrice)
        SELECT @OrderId, ProductId, Quantity, UnitPrice
        FROM @PricedItems;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH;
END;
GO

-- Example order placement. Uncomment and run after the setup script:
-- DECLARE @Items dbo.OrderItemInputType;
-- INSERT INTO @Items (ProductId, Quantity) VALUES (1, 2), (2, 1);
-- DECLARE @NewOrderId INT;
-- EXEC dbo.PlaceOrder
--     @CustomerName = N'Sample Customer',
--     @Items = @Items,
--     @OrderId = @NewOrderId OUTPUT;
-- SELECT @NewOrderId AS OrderId;
