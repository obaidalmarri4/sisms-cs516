using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace SISMS.Api.Models;

public class SaleItem
{
    public int Id { get; set; }

    public int SaleId { get; set; }

    [JsonIgnore]
    public Sale? Sale { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    [Range(0, double.MaxValue)]
    public double UnitPrice { get; set; }

    [Range(0, double.MaxValue)]
    public double Subtotal { get; set; }
}
