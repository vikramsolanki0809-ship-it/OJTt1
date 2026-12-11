using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using ProductManagementAPI.Configuration;
using ProductManagementAPI.Interfaces;
using ProductManagementAPI.Models;

namespace ProductManagementAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController : ControllerBase
{
    private const string CategoriesCacheKey = "categories:all";
    private readonly ICategoryRepository _categoryRepository;
    private readonly IMemoryCache _cache;
    private readonly TimeSpan _categoryCacheDuration;

    public CategoriesController(
        ICategoryRepository categoryRepository,
        IMemoryCache cache,
        IOptions<CacheSettings> cacheSettings)
    {
        _categoryRepository = categoryRepository;
        _cache = cache;
        _categoryCacheDuration = TimeSpan.FromSeconds(
            cacheSettings.Value.CategoryExpirationSeconds);
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<Category>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<Category>>> GetAll(
        CancellationToken cancellationToken)
    {
        if (!_cache.TryGetValue(CategoriesCacheKey, out IReadOnlyList<Category>? categories)
            || categories is null)
        {
            categories = await _categoryRepository.GetAllAsync(cancellationToken);
            _cache.Set(CategoriesCacheKey, categories, _categoryCacheDuration);
        }

        return Ok(categories);
    }
}
