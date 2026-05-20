using System.ComponentModel.DataAnnotations;

namespace SISMS.Api.DTOs;

public class SaleItemInputDto
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}

public class SaleCreateDto
{
    [Required, MinLength(1, ErrorMessage = "At least one item is required")]
    public List<SaleItemInputDto> Items { get; set; } = new();
}
