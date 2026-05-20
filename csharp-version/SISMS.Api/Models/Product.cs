using System.ComponentModel.DataAnnotations;

namespace SISMS.Api.Models;

public class Product
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Category { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Supplier { get; set; } = string.Empty;

    [Range(0, double.MaxValue, ErrorMessage = "Price must be >= 0")]
    public double Price { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Quantity must be >= 0")]
    public int Quantity { get; set; }

    [Range(0, int.MaxValue)]
    public int LowStockThreshold { get; set; } = 5;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
