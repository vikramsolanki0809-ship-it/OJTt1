using ProductManagementAPI.Models;

namespace ProductManagementAPI.Interfaces;

public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken);
}
