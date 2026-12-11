using System.Data;
using Microsoft.Data.SqlClient;
using ProductManagementAPI.Interfaces;
using ProductManagementAPI.Models;

namespace ProductManagementAPI.Data;

public class OrderRepository : IOrderRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public OrderRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<int> PlaceOrderAsync(Order order, CancellationToken cancellationToken)
    {
        var distinctProductCount = order.Items.Select(item => item.ProductId).Distinct().Count();
        if (distinctProductCount != order.Items.Count)
        {
            throw new OrderRequestException(
                "Each product can appear only once in an order. Combine quantities for duplicate products.");
        }

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            decimal totalAmount = 0;
            var pricedItems = new List<(OrderItem Item, decimal UnitPrice)>(order.Items.Count);

            foreach (var item in order.Items)
            {
                const string updateStockQuery = """
                    UPDATE dbo.Products
                    SET StockQuantity = StockQuantity - @Quantity
                    OUTPUT INSERTED.Price
                    WHERE ProductId = @ProductId
                      AND StockQuantity >= @Quantity;
                    """;

                await using var stockCommand = new SqlCommand(
                    updateStockQuery,
                    connection,
                    transaction);
                stockCommand.Parameters.Add("@ProductId", SqlDbType.Int).Value = item.ProductId;
                stockCommand.Parameters.Add("@Quantity", SqlDbType.Int).Value = item.Quantity;

                var priceResult = await stockCommand.ExecuteScalarAsync(cancellationToken);
                if (priceResult is null or DBNull)
                {
                    throw new OrderRequestException(
                        $"Product {item.ProductId} does not exist or does not have enough stock.");
                }

                var unitPrice = Convert.ToDecimal(priceResult);
                pricedItems.Add((item, unitPrice));
                totalAmount += unitPrice * item.Quantity;
            }

            const string insertOrderQuery = """
                INSERT INTO dbo.Orders (CustomerName, TotalAmount)
                OUTPUT INSERTED.OrderId
                VALUES (@CustomerName, @TotalAmount);
                """;

            int orderId;
            await using (var orderCommand = new SqlCommand(
                insertOrderQuery,
                connection,
                transaction))
            {
                orderCommand.Parameters.Add("@CustomerName", SqlDbType.NVarChar, 200).Value =
                    order.CustomerName;
                orderCommand.Parameters.Add("@TotalAmount", SqlDbType.Decimal).Value = totalAmount;
                orderCommand.Parameters["@TotalAmount"].Precision = 18;
                orderCommand.Parameters["@TotalAmount"].Scale = 2;

                orderId = Convert.ToInt32(
                    await orderCommand.ExecuteScalarAsync(cancellationToken));
            }

            const string insertOrderItemQuery = """
                INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity, UnitPrice)
                VALUES (@OrderId, @ProductId, @Quantity, @UnitPrice);
                """;

            foreach (var (item, unitPrice) in pricedItems)
            {
                await using var itemCommand = new SqlCommand(
                    insertOrderItemQuery,
                    connection,
                    transaction);
                itemCommand.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
                itemCommand.Parameters.Add("@ProductId", SqlDbType.Int).Value = item.ProductId;
                itemCommand.Parameters.Add("@Quantity", SqlDbType.Int).Value = item.Quantity;
                itemCommand.Parameters.Add("@UnitPrice", SqlDbType.Decimal).Value = unitPrice;
                itemCommand.Parameters["@UnitPrice"].Precision = 10;
                itemCommand.Parameters["@UnitPrice"].Scale = 2;

                await itemCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return orderId;
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<Order?> GetByIdAsync(int orderId, CancellationToken cancellationToken)
    {
        const string query = """
            SELECT o.OrderId, o.OrderDate, o.CustomerName, o.TotalAmount,
                   i.OrderItemId, i.ProductId, i.Quantity, i.UnitPrice
            FROM dbo.Orders AS o
            LEFT JOIN dbo.OrderItems AS i ON i.OrderId = o.OrderId
            WHERE o.OrderId = @OrderId
            ORDER BY i.OrderItemId;
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(query, connection);
        command.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        var order = new Order
        {
            OrderId = reader.GetInt32(0),
            OrderDate = reader.GetDateTime(1),
            CustomerName = reader.GetString(2),
            TotalAmount = reader.GetDecimal(3)
        };

        do
        {
            if (!reader.IsDBNull(4))
            {
                order.Items.Add(new OrderItem
                {
                    OrderItemId = reader.GetInt32(4),
                    OrderId = order.OrderId,
                    ProductId = reader.GetInt32(5),
                    Quantity = reader.GetInt32(6),
                    UnitPrice = reader.GetDecimal(7)
                });
            }
        }
        while (await reader.ReadAsync(cancellationToken));

        return order;
    }
}

public sealed class OrderRequestException : Exception
{
    public OrderRequestException(string message)
        : base(message)
    {
    }

    public OrderRequestException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
