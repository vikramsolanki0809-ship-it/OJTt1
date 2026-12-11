using ProductManagementAPI.Models;

namespace ProductManagementAPI.Interfaces;

public interface IOrderRepository
{
    Task<int> PlaceOrderAsync(Order order, CancellationToken cancellationToken);

    Task<Order?> GetByIdAsync(int orderId, CancellationToken cancellationToken);
}
