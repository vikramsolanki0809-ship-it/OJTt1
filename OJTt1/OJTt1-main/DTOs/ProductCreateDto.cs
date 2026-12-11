using System.ComponentModel.DataAnnotations;

namespace ProductManagementAPI.DTOs;

public class ProductCreateDto
{
    [Required]
    [StringLength(150, MinimumLength = 1)]
    public string ProductName { get; set; } = string.Empty;

    [Range(typeof(decimal), "0", "99999999.99")]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }

    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }
}
