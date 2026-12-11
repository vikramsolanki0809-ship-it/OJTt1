using System.Data;
using Microsoft.Data.SqlClient;
using ProductManagementAPI.Interfaces;
using ProductManagementAPI.Models;

namespace ProductManagementAPI.Data;

public class ProductRepository : IProductRepository
{
    private const string ProductColumns =
        "ProductId, ProductName, Price, StockQuantity, CategoryId";

    private readonly IDbConnectionFactory _connectionFactory;

    public ProductRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken)
    {
        var products = new List<Product>();
        var query = $"SELECT {ProductColumns} FROM dbo.Products ORDER BY ProductId;";

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(query, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            products.Add(ReadProduct(reader));
        }

        return products;
    }

    public IReadOnlyList<Product> GetAllDisconnected()
    {
        var products = new List<Product>();
        var query = $"SELECT {ProductColumns} FROM dbo.Products ORDER BY ProductId;";

        using var connection = _connectionFactory.CreateConnection();
        using var adapter = new SqlDataAdapter(query, connection);
        var dataSet = new DataSet();
        adapter.Fill(dataSet, "Products");
        var table = dataSet.Tables["Products"]
            ?? throw new InvalidOperationException("The product query did not return a result table.");

        foreach (DataRow row in table.Rows)
        {
            products.Add(new Product
            {
                ProductId = row.Field<int>(nameof(Product.ProductId)),
                ProductName = row.Field<string>(nameof(Product.ProductName))
                    ?? throw new InvalidOperationException("The database returned a product without a name."),
                Price = row.Field<decimal>(nameof(Product.Price)),
                StockQuantity = row.Field<int>(nameof(Product.StockQuantity)),
                CategoryId = row.Field<int>(nameof(Product.CategoryId))
            });
        }

        return products;
    }

    public async Task<Product?> GetByIdAsync(int productId, CancellationToken cancellationToken)
    {
        var query = $"SELECT {ProductColumns} FROM dbo.Products WHERE ProductId = @ProductId;";

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(query, connection);
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;

        await using var reader = await command.ExecuteReaderAsync(
            CommandBehavior.SingleRow,
            cancellationToken);

        return await reader.ReadAsync(cancellationToken) ? ReadProduct(reader) : null;
    }

    public async Task<int> CreateAsync(Product product, CancellationToken cancellationToken)
    {
        const string query = """
            INSERT INTO dbo.Products (ProductName, Price, StockQuantity, CategoryId)
            VALUES (@ProductName, @Price, @StockQuantity, @CategoryId);
            SELECT CONVERT(INT, SCOPE_IDENTITY());
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(query, connection);
        AddProductParameters(command, product);

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(result);
    }

    public async Task<bool> UpdateAsync(
        int productId,
        Product product,
        CancellationToken cancellationToken)
    {
        const string query = """
            UPDATE dbo.Products
            SET ProductName = @ProductName,
                Price = @Price,
                StockQuantity = @StockQuantity,
                CategoryId = @CategoryId
            WHERE ProductId = @ProductId;
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(query, connection);
        AddProductParameters(command, product);
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    public async Task<bool> DeleteAsync(int productId, CancellationToken cancellationToken)
    {
        const string query = "DELETE FROM dbo.Products WHERE ProductId = @ProductId;";

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(query, connection);
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private static Product ReadProduct(SqlDataReader reader)
    {
        return new Product
        {
            ProductId = reader.GetInt32(0),
            ProductName = reader.GetString(1),
            Price = reader.GetDecimal(2),
            StockQuantity = reader.GetInt32(3),
            CategoryId = reader.GetInt32(4)
        };
    }

    private static void AddProductParameters(SqlCommand command, Product product)
    {
        command.Parameters.Add("@ProductName", SqlDbType.NVarChar, 150).Value = product.ProductName;
        command.Parameters.Add("@Price", SqlDbType.Decimal).Value = product.Price;
        command.Parameters["@Price"].Precision = 10;
        command.Parameters["@Price"].Scale = 2;
        command.Parameters.Add("@StockQuantity", SqlDbType.Int).Value = product.StockQuantity;
        command.Parameters.Add("@CategoryId", SqlDbType.Int).Value = product.CategoryId;
    }
}
