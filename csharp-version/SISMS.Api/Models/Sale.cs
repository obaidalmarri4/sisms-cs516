using System.ComponentModel.DataAnnotations;

namespace SISMS.Api.Models;

public class Sale
{
    public int Id { get; set; }

    [Range(0, double.MaxValue)]
    public double Total { get; set; }

    public int? UserId { get; set; }
    public User? User { get; set; }

    public DateTime SaleDate { get; set; } = DateTime.UtcNow;

    public List<SaleItem> Items { get; set; } = new();
}
