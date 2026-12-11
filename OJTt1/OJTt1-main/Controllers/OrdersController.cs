using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using ProductManagementAPI.Caching;
using ProductManagementAPI.Data;
using ProductManagementAPI.DTOs;
using ProductManagementAPI.Interfaces;
using ProductManagementAPI.Models;

namespace ProductManagementAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IOrderRepository _orderRepository;
    private readonly IMemoryCache _cache;

    public OrdersController(IOrderRepository orderRepository, IMemoryCache cache)
    {
        _orderRepository = orderRepository;
        _cache = cache;
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<Order>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Order>> GetById(int id, CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByIdAsync(id, cancellationToken);
        return order is null ? NotFound() : Ok(order);
    }

    [HttpPost]
    [ProducesResponseType<Order>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Order>> Place(
        OrderCreateDto request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerName))
        {
            return BadRequest(new ProblemDetails { Detail = "CustomerName is required." });
        }

        var order = new Order
        {
            CustomerName = request.CustomerName.Trim(),
            Items = request.Items.Select(item => new OrderItem
            {
                ProductId = item.ProductId,
                Quantity = item.Quantity
            }).ToList()
        };

        try
        {
            order.OrderId = await _orderRepository.PlaceOrderAsync(order, cancellationToken);
        }
        catch (OrderRequestException exception)
        {
            return BadRequest(new ProblemDetails { Detail = exception.Message });
        }

        _cache.Remove(ProductCacheKeys.All);
        _cache.Remove(ProductCacheKeys.Disconnected);

        var createdOrder = await _orderRepository.GetByIdAsync(order.OrderId, cancellationToken);
        if (createdOrder is null)
        {
            throw new InvalidOperationException(
                $"Order {order.OrderId} was created but could not be read back.");
        }

        return CreatedAtAction(nameof(GetById), new { id = createdOrder.OrderId }, createdOrder);
    }
}
