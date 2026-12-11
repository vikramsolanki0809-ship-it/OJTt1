using ProductManagementAPI.Models;

namespace ProductManagementAPI.Interfaces;

public interface IProductRepository
{
    Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken);

    IReadOnlyList<Product> GetAllDisconnected();

    Task<Product?> GetByIdAsync(int productId, CancellationToken cancellationToken);

    Task<int> CreateAsync(Product product, CancellationToken cancellationToken);

    Task<bool> UpdateAsync(int productId, Product product, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(int productId, CancellationToken cancellationToken);
}
