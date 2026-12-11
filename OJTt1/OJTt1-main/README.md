# ProductManagementAPI

## 1. Project introduction and objectives

ProductManagementAPI is a beginner-friendly ASP.NET Core Web API for managing products, categories, and customer orders in SQL Server. It was created for the college assignment **“Develop a Custom ADO.NET Data Service with Caching and Web API Endpoints.”**

The project demonstrates:

- Direct ADO.NET data access with `Microsoft.Data.SqlClient` (no Entity Framework Core or Dapper).
- Product CRUD operations using parameterized SQL.
- Connected retrieval with `SqlDataReader`.
- Disconnected retrieval with `SqlDataAdapter` and `DataSet`.
- Dependency injection and a connection factory.
- REST endpoints that accept and return JSON.
- In-memory caching with configurable expiration.
- Atomic order placement using an ADO.NET `SqlTransaction`.

## 2. Technologies

| Technology | Use in this project |
|---|---|
| C# and .NET 10 | Application language and runtime |
| ASP.NET Core Web API | HTTP endpoints, routing, JSON serialization, and request validation |
| Microsoft SQL Server Express | Relational database (`ProductDB`) |
| ADO.NET / `Microsoft.Data.SqlClient` | SQL connections, commands, readers, adapters, and transactions |
| `IMemoryCache` | In-process caching of product and category lists |
| Postman or VS Code REST Client | Manually sending and inspecting API requests |

The project targets `net10.0`. Its package references are in `ProductManagementAPI.csproj`.

## 3. Architecture

The request/data flow is:

```text
HTTP client (Postman or .http file)
        |
        v
ASP.NET Core controller
  - validates/handles HTTP requests
  - reads or invalidates memory cache
        |
        v
Repository interface and implementation
  - contains ADO.NET queries and mapping
        |
        v
IDbConnectionFactory / DbConnectionFactory
        |
        v
SQL Server: ProductDB
```

Controllers translate HTTP requests into repository calls and choose HTTP response codes. Repositories perform database work and map database rows to C# models. The connection factory centralizes connection-string access and creation of `SqlConnection` instances. Services are registered in `Program.cs`.

## 4. Folder structure

```text
ProductManagementAPI/
├── Caching/
│   └── ProductCacheKeys.cs
├── Configuration/
│   └── CacheSettings.cs
├── Controllers/
│   ├── CategoriesController.cs
│   ├── OrdersController.cs
│   └── ProductsController.cs
├── Data/
│   ├── CategoryRepository.cs
│   ├── DbConnectionFactory.cs
│   ├── IDbConnectionFactory.cs
│   ├── OrderRepository.cs
│   └── ProductRepository.cs
├── DTOs/
│   ├── OrderCreateDto.cs
│   ├── OrderItemCreateDto.cs
│   ├── ProductCreateDto.cs
│   └── ProductUpdateDto.cs
├── Interfaces/
│   ├── ICategoryRepository.cs
│   ├── IOrderRepository.cs
│   └── IProductRepository.cs
├── Models/
│   ├── Category.cs
│   ├── Order.cs
│   ├── OrderItem.cs
│   └── Product.cs
├── Properties/
│   └── launchSettings.json
├── appsettings.Development.json
├── appsettings.json
├── DatabaseSetup.sql
├── ProductManagementAPI.csproj
├── ProductManagementAPI.http
├── Program.cs
└── README.md
```

`bin/` and `obj/` are generated when the project is built and are not source files.

## 5. SQL Server database design

`DatabaseSetup.sql` creates the `ProductDB` database, the tables and constraints below, indexes, five sample categories, ten sample products, and a SQL order-placement procedure.

The API's `OrderRepository` currently places orders using its own ADO.NET transaction. It does **not** call the procedure in the setup script; the procedure remains available as a SQL-side example.

## 6. Tables and relationships

| Table | Main columns | Purpose |
|---|---|---|
| `Categories` | `CategoryId` (identity primary key), `CategoryName` (required), `Description` | Product categories |
| `Products` | `ProductId` (identity primary key), `ProductName`, `Price`, `StockQuantity`, `CategoryId` | Products and current inventory |
| `Orders` | `OrderId` (identity primary key), `OrderDate`, `CustomerName`, `TotalAmount` | Order header |
| `OrderItems` | `OrderItemId` (identity primary key), `OrderId`, `ProductId`, `Quantity`, `UnitPrice` | Products and quantities belonging to an order |

Relationships:

- One category can contain many products. `Products.CategoryId` is a foreign key to `Categories.CategoryId`.
- One order contains one or more order items. `OrderItems.OrderId` is a foreign key to `Orders.OrderId`.
- A product can appear in many orders. `OrderItems.ProductId` is a foreign key to `Products.ProductId`.

Primary keys uniquely identify rows. Foreign keys ensure a product refers to an existing category and an order item refers to an existing order and product. The schema also includes constraints for nonnegative prices/stock/totals, positive item quantities, nonempty names, and unique category and product names. Indexes support common lookups by product category, order date, and order-item product.

`OrderItems` also has a unique constraint on `(OrderId, ProductId)`. Accordingly, the API expects each product only once per order; combine quantities for duplicate product IDs before sending the request.

## 7. ADO.NET connected architecture

Connected retrieval keeps the database connection open while the query is being executed and its rows are read. In `ProductRepository.GetAllAsync`, the repository:

1. Creates a `SqlConnection` using `IDbConnectionFactory`.
2. Opens the connection asynchronously.
3. Creates a `SqlCommand`.
4. Reads rows with `SqlDataReader`.
5. Maps each row to a `Product`.

The reader is forward-only and reads one row at a time. `await using` disposes the connection, command, and reader when the operation finishes. `GetByIdAsync` uses the same connected pattern.

## 8. ADO.NET disconnected architecture

`ProductRepository.GetAllDisconnected` demonstrates disconnected retrieval:

1. Creates a `SqlConnection` and `SqlDataAdapter`.
2. Fills a `DataSet` named `Products`.
3. Reads the in-memory `DataTable` from the `DataSet` and maps rows to `Product` objects.

The adapter opens and closes the database connection as needed during `Fill`. The returned product objects are then read from memory, not from an open database connection. This path is exposed at `GET /api/products/disconnected`.

## 9. Product CRUD

Product CRUD is implemented in `ProductRepository` and exposed through `ProductsController`:

- **Create:** `CreateAsync` inserts a row and returns its identity with `SCOPE_IDENTITY()`.
- **Read:** `GetAllAsync`, `GetAllDisconnected`, and `GetByIdAsync` retrieve product rows.
- **Update:** `UpdateAsync` changes a product's name, price, stock, and category.
- **Delete:** `DeleteAsync` deletes a product by ID. SQL Server's foreign key prevents deleting a product referenced by an order; the controller returns a conflict response.

Product request DTOs (`ProductCreateDto` and `ProductUpdateDto`) define validation rules for name length, nonnegative price and stock, and a positive category ID. A category ID that does not exist is rejected by the database foreign key and reported as a bad request.

## 10. Parameterized SQL queries

Commands pass user-supplied values separately from SQL text using `SqlParameter`, for example `@ProductId`, `@ProductName`, `@Price`, and `@CategoryId`. The order repository also parameterizes customer name, IDs, quantities, and prices.

Parameterized queries ensure input is treated as data rather than executable SQL, and help avoid SQL injection. Table and column names in the product list query are fixed source-code constants, not values supplied by the request.

## 11–12. Order transaction management, commit, and rollback

`OrderRepository.PlaceOrderAsync` performs these operations on the same open `SqlConnection` and `SqlTransaction`:

1. For each requested product, subtracts the requested quantity only if the product exists and has enough stock. `OUTPUT INSERTED.Price` captures the price used for the order.
2. Calculates the total from the captured prices.
3. Inserts an `Orders` row.
4. Inserts each `OrderItems` row.
5. Calls `CommitAsync` if every step succeeds.

Every `SqlCommand` participating in the operation receives that same connection and transaction. If a stock check or database command fails, the catch block calls `RollbackAsync` and rethrows the exception. Thus, an order cannot be left partially saved and stock changes made earlier in the transaction are undone.

The `dbo.PlaceOrder` procedure in `DatabaseSetup.sql` is a separate SQL-side example of a transaction. The API implementation uses the ADO.NET transaction described above.

## 13–14. API endpoints and JSON

Controllers use ASP.NET Core's JSON input/output formatting. `[ApiController]` applies automatic model validation for invalid DTOs. Routes are relative to the application base URL (the default HTTP profile uses `http://localhost:5117`).

| Method | Route | Description | Typical success response |
|---|---|---|---|
| `GET` | `/api/categories` | List categories (cached) | `200 OK`, JSON array |
| `GET` | `/api/products` | List products using connected reader (cached) | `200 OK`, JSON array |
| `GET` | `/api/products/disconnected` | List products using `DataSet` (cached separately) | `200 OK`, JSON array |
| `GET` | `/api/products/{id}` | Get one product | `200 OK`; `404 Not Found` if missing |
| `POST` | `/api/products` | Create a product | `201 Created`; `400` invalid category/input; `409` duplicate name |
| `PUT` | `/api/products/{id}` | Replace editable product fields | `204 No Content`; `404` missing; `400` invalid category/input; `409` duplicate name |
| `DELETE` | `/api/products/{id}` | Delete a product | `204 No Content`; `404` missing; `409` if used by an order |
| `POST` | `/api/orders` | Place an order and update stock atomically | `201 Created`; `400 Bad Request` for invalid items or insufficient stock |
| `GET` | `/api/orders/{id}` | Get an order with its items | `200 OK`; `404 Not Found` if missing |

Example product request (`POST /api/products`):

```json
{
  "productName": "Desk Lamp",
  "price": 32.5,
  "stockQuantity": 12,
  "categoryId": 3
}
```

Example product response:

```json
{
  "productId": 11,
  "productName": "Desk Lamp",
  "price": 32.50,
  "stockQuantity": 12,
  "categoryId": 3
}
```

Example order request (`POST /api/orders`):

```json
{
  "customerName": "Sample Customer",
  "items": [
    {
      "productId": 1,
      "quantity": 2
    },
    {
      "productId": 2,
      "quantity": 1
    }
  ]
}
```

Example order response (IDs and values are generated by the database):

```json
{
  "orderId": 1,
  "orderDate": "2026-12-06T13:30:00",
  "customerName": "Sample Customer",
  "totalAmount": 89.48,
  "items": [
    {
      "orderItemId": 1,
      "orderId": 1,
      "productId": 1,
      "quantity": 2,
      "unitPrice": 24.99
    },
    {
      "orderItemId": 2,
      "orderId": 1,
      "productId": 2,
      "quantity": 1,
      "unitPrice": 39.50
    }
  ]
}
```

The example total is illustrative; the API calculates it from current database prices.

## 15–16. In-memory cache, expiration, and invalidation

`Program.cs` registers `IMemoryCache`. `ProductsController` caches connected and disconnected product lists under separate keys defined in `ProductCacheKeys.cs`. `CategoriesController` caches the category list. A cache miss triggers a repository read; a hit returns the saved in-memory list.

Cache durations are configured in the `CacheSettings` section of `appsettings.json`:

```json
"CacheSettings": {
  "ProductExpirationSeconds": 60,
  "CategoryExpirationSeconds": 300
}
```

`CacheSettings.cs` validates each duration to be between 1 and 86400 seconds, and `Program.cs` validates the options at application startup. Values can be overridden with the standard .NET configuration system, including environment variables such as `CacheSettings__ProductExpirationSeconds`.

Successful product create, update, and delete operations invalidate both product-list caches. Successful order placement also invalidates both lists because it changes stock. Category reads expire according to their configured duration. There are no category write endpoints in this project.

`IMemoryCache` is local to the API process: a restart clears its entries, and it is not shared across multiple API instances.

## 17. Database configuration

`appsettings.json` contains the local-development connection string:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=ProductDB;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

This uses Windows Authentication; it contains no username or password. `DbConnectionFactory` reads the `DefaultConnection` setting and creates `SqlConnection` instances. If your SQL Server instance name differs, change only the `Server` value. Avoid committing passwords or other secrets; use a secure configuration provider or environment variable if authentication requirements change.

## 18. Installation and execution

Prerequisites:

- .NET 10 SDK.
- A running SQL Server instance with permission to create/use `ProductDB`.
- Optional: SQL Server Management Studio (SSMS).

### Create or initialize the database

From SSMS, connect to `localhost\SQLEXPRESS` using Windows Authentication, open `DatabaseSetup.sql`, and execute the script.

Alternatively, in PowerShell from the project directory:

```powershell
sqlcmd -S ".\SQLEXPRESS" -E -C -b -i ".\DatabaseSetup.sql"
```

The script is designed to be rerun: it creates missing database objects and inserts sample rows only when their names are not already present.

### Restore, build, and run

From PowerShell:

```powershell
cd "D:\kaaze\saurya\OJTt1\ProductManagementAPI"
dotnet restore
dotnet build
dotnet run --launch-profile http
```

On a machine where `dotnet` is not on `PATH`, use the installed executable directly:

```powershell
& "C:\Program Files\dotnet\dotnet.exe" restore
& "C:\Program Files\dotnet\dotnet.exe" build
& "C:\Program Files\dotnet\dotnet.exe" run --launch-profile http
```

The HTTP launch profile listens at `http://localhost:5117`. In the Development environment, the OpenAPI document is available at `http://localhost:5117/openapi/v1.json`.

## 19. Testing with Postman

1. Start SQL Server and execute `DatabaseSetup.sql` if the database has not yet been created.
2. Start the API with `dotnet run --launch-profile http`.
3. In Postman, use `http://localhost:5117` as the base URL.
4. For requests with a body, select **Body → raw → JSON** and set `Content-Type: application/json`.
5. Try `GET /api/categories` and `GET /api/products` first to obtain category and product IDs.
6. To test product CRUD, send the create request below, then use its returned `productId` for `GET`, `PUT`, or `DELETE`.
7. To test disconnected retrieval, send `GET /api/products/disconnected`.
8. To test order placement, send the order example from Section 13–14 with product IDs that exist and quantities that are in stock. Then call `GET /api/orders/{returnedOrderId}` and `GET /api/products` to see the order and updated stock.
9. To test rollback, submit an order containing one available item and another item with a quantity greater than its available stock. The API returns `400 Bad Request`; the transaction restores any stock changes made for earlier items in that request.

The project also includes `ProductManagementAPI.http`, which contains sample requests for use with a compatible VS Code REST Client extension.
