using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using ProductManagementAPI.Caching;
using ProductManagementAPI.Configuration;
using ProductManagementAPI.DTOs;
using ProductManagementAPI.Interfaces;
using ProductManagementAPI.Models;

namespace ProductManagementAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductRepository _productRepository;
    private readonly IMemoryCache _cache;
    private readonly TimeSpan _productCacheDuration;

    public ProductsController(
        IProductRepository productRepository,
        IMemoryCache cache,
        IOptions<CacheSettings> cacheSettings)
    {
        _productRepository = productRepository;
        _cache = cache;
        _productCacheDuration = TimeSpan.FromSeconds(
            cacheSettings.Value.ProductExpirationSeconds);
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<Product>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<Product>>> GetAll(
        CancellationToken cancellationToken)
    {
        if (!_cache.TryGetValue(ProductCacheKeys.All, out IReadOnlyList<Product>? products)
            || products is null)
        {
            products = await _productRepository.GetAllAsync(cancellationToken);
            _cache.Set(ProductCacheKeys.All, products, _productCacheDuration);
        }

        return Ok(products);
    }

    [HttpGet("disconnected")]
    [ProducesResponseType<IReadOnlyList<Product>>(StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<Product>> GetAllDisconnected()
    {
        if (!_cache.TryGetValue(ProductCacheKeys.Disconnected, out IReadOnlyList<Product>? products)
            || products is null)
        {
            products = _productRepository.GetAllDisconnected();
            _cache.Set(ProductCacheKeys.Disconnected, products, _productCacheDuration);
        }

        return Ok(products);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<Product>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Product>> GetById(int id, CancellationToken cancellationToken)
    {
        var product = await _productRepository.GetByIdAsync(id, cancellationToken);
        return product is null ? NotFound() : Ok(product);
    }

    [HttpPost]
    [ProducesResponseType<Product>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Product>> Create(
        ProductCreateDto request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.ProductName))
        {
            return BadRequest(new ProblemDetails { Detail = "ProductName is required." });
        }

        var product = new Product
        {
            ProductName = request.ProductName.Trim(),
            Price = request.Price,
            StockQuantity = request.StockQuantity,
            CategoryId = request.CategoryId
        };

        try
        {
            product.ProductId = await _productRepository.CreateAsync(product, cancellationToken);
        }
        catch (SqlException exception) when (exception.Number is 2601 or 2627)
        {
            return Conflict(new ProblemDetails { Detail = "A product with that name already exists." });
        }
        catch (SqlException exception) when (exception.Number == 547)
        {
            return BadRequest(new ProblemDetails { Detail = "CategoryId must reference an existing category." });
        }

        InvalidateProductLists();
        return CreatedAtAction(nameof(GetById), new { id = product.ProductId }, product);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        int id,
        ProductUpdateDto request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.ProductName))
        {
            return BadRequest(new ProblemDetails { Detail = "ProductName is required." });
        }

        var product = new Product
        {
            ProductId = id,
            ProductName = request.ProductName.Trim(),
            Price = request.Price,
            StockQuantity = request.StockQuantity,
            CategoryId = request.CategoryId
        };

        bool updated;
        try
        {
            updated = await _productRepository.UpdateAsync(id, product, cancellationToken);
        }
        catch (SqlException exception) when (exception.Number is 2601 or 2627)
        {
            return Conflict(new ProblemDetails { Detail = "A product with that name already exists." });
        }
        catch (SqlException exception) when (exception.Number == 547)
        {
            return BadRequest(new ProblemDetails { Detail = "CategoryId must reference an existing category." });
        }

        if (!updated)
        {
            return NotFound();
        }

        InvalidateProductLists();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        bool deleted;
        try
        {
            deleted = await _productRepository.DeleteAsync(id, cancellationToken);
        }
        catch (SqlException exception) when (exception.Number == 547)
        {
            return Conflict(new ProblemDetails
            {
                Detail = "This product is used by an order and cannot be deleted."
            });
        }

        if (!deleted)
        {
            return NotFound();
        }

        InvalidateProductLists();
        return NoContent();
    }

    private void InvalidateProductLists()
    {
        _cache.Remove(ProductCacheKeys.All);
        _cache.Remove(ProductCacheKeys.Disconnected);
    }
}
