using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SISMS.Api.Data;
using SISMS.Api.DTOs;
using SISMS.Api.Models;

namespace SISMS.Api.Controllers;

[ApiController]
[Route("api/products")]
[Authorize]
public class ProductsController : ControllerBase
{
    private readonly SismsDbContext _db;

    public ProductsController(SismsDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var products = await _db.Products.OrderByDescending(p => p.Id).ToListAsync();
        return Ok(products.Select(MapToResponse));
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string q)
    {
        if (string.IsNullOrWhiteSpace(q))
        {
            return BadRequest(new { error = "Query 'q' is required" });
        }

        int idMatch = int.TryParse(q, out var n) ? n : -1;
        var rows = await _db.Products
            .Where(p => p.Id == idMatch || EF.Functions.Like(p.Name, $"%{q}%"))
            .OrderByDescending(p => p.Id)
            .ToListAsync();

        return Ok(rows.Select(MapToResponse));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetOne(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return NotFound(new { error = "Product not found" });
        return Ok(MapToResponse(product));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] ProductCreateDto dto)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var product = new Product
        {
            Name = dto.Name,
            Category = dto.Category ?? "",
            Supplier = dto.Supplier ?? "",
            Price = dto.Price,
            Quantity = dto.Quantity,
            LowStockThreshold = dto.LowStockThreshold
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetOne), new { id = product.Id }, MapToResponse(product));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] ProductUpdateDto dto)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var product = await _db.Products.FindAsync(id);
        if (product is null) return NotFound(new { error = "Product not found" });

        if (dto.Name is not null) product.Name = dto.Name;
        if (dto.Category is not null) product.Category = dto.Category;
        if (dto.Supplier is not null) product.Supplier = dto.Supplier;
        if (dto.Price.HasValue) product.Price = dto.Price.Value;
        if (dto.Quantity.HasValue) product.Quantity = dto.Quantity.Value;
        if (dto.LowStockThreshold.HasValue) product.LowStockThreshold = dto.LowStockThreshold.Value;
        product.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(MapToResponse(product));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return NotFound(new { error = "Product not found" });

        var usageCount = await _db.SaleItems.CountAsync(si => si.ProductId == id);
        if (usageCount > 0)
        {
            return BadRequest(new
            {
                error = $"Cannot delete product: it appears in {usageCount} sale record(s). Delete those sales first."
            });
        }

        _db.Products.Remove(product);
        await _db.SaveChangesAsync();
        return Ok(new { message = "Product deleted", id });
    }

    private static object MapToResponse(Product p) => new
    {
        id = p.Id,
        name = p.Name,
        category = p.Category,
        supplier = p.Supplier,
        price = p.Price,
        quantity = p.Quantity,
        low_stock_threshold = p.LowStockThreshold,
        created_at = p.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),
        updated_at = p.UpdatedAt.ToString("yyyy-MM-dd HH:mm:ss")
    };
}
