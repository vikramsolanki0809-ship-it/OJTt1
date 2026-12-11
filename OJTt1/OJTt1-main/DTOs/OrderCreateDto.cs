using System.ComponentModel.DataAnnotations;

namespace ProductManagementAPI.DTOs;

public class OrderCreateDto
{
    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string CustomerName { get; set; } = string.Empty;

    [Required]
    [MinLength(1)]
    public List<OrderItemCreateDto> Items { get; set; } = new();
}
