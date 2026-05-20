using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SISMS.Api.Data;
using SISMS.Api.DTOs;
using SISMS.Api.Models;

namespace SISMS.Api.Controllers;

[ApiController]
[Route("api/sales")]
[Authorize]
public class SalesController : ControllerBase
{
    private readonly SismsDbContext _db;

    public SalesController(SismsDbContext db) => _db = db;

    private int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var sales = await _db.Sales
            .Include(s => s.Items)
            .OrderByDescending(s => s.Id)
            .ToListAsync();
        return Ok(sales.Select(MapSale));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetOne(int id)
    {
        var sale = await _db.Sales
            .Include(s => s.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(s => s.Id == id);
        if (sale is null) return NotFound(new { error = "Sale not found" });
        return Ok(MapSaleWithProductNames(sale));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SaleCreateDto dto)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        if (dto.Items is null || dto.Items.Count == 0)
            return BadRequest(new { error = "At least one item is required" });

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            double total = 0;
            var sale = new Sale { UserId = CurrentUserId, SaleDate = DateTime.UtcNow };
            _db.Sales.Add(sale);

            foreach (var item in dto.Items)
            {
                var product = await _db.Products.FindAsync(item.ProductId);
                if (product is null)
                {
                    return NotFound(new { error = $"Product {item.ProductId} not found" });
                }
                if (product.Quantity < item.Quantity)
                {
                    return BadRequest(new
                    {
                        error = $"Insufficient stock for \"{product.Name}\" (available: {product.Quantity}, requested: {item.Quantity})"
                    });
                }

                var subtotal = product.Price * item.Quantity;
                total += subtotal;

                sale.Items.Add(new SaleItem
                {
                    ProductId = product.Id,
                    Quantity = item.Quantity,
                    UnitPrice = product.Price,
                    Subtotal = subtotal
                });

                product.Quantity -= item.Quantity;
                product.UpdatedAt = DateTime.UtcNow;
            }

            sale.Total = total;
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            var created = await _db.Sales
                .Include(s => s.Items).ThenInclude(i => i.Product)
                .FirstAsync(s => s.Id == sale.Id);

            return CreatedAtAction(nameof(GetOne), new { id = sale.Id }, MapSaleWithProductNames(created));
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] SaleCreateDto dto)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var sale = await _db.Sales.Include(s => s.Items).FirstOrDefaultAsync(s => s.Id == id);
        if (sale is null) return NotFound(new { error = "Sale not found" });

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            // Restore stock from old items
            foreach (var oi in sale.Items.ToList())
            {
                var oldProduct = await _db.Products.FindAsync(oi.ProductId);
                if (oldProduct is not null) oldProduct.Quantity += oi.Quantity;
                _db.SaleItems.Remove(oi);
            }
            sale.Items.Clear();

            // Apply new items
            double total = 0;
            foreach (var item in dto.Items)
            {
                var product = await _db.Products.FindAsync(item.ProductId);
                if (product is null)
                    return NotFound(new { error = $"Product {item.ProductId} not found" });
                if (product.Quantity < item.Quantity)
                {
                    return BadRequest(new
                    {
                        error = $"Insufficient stock for \"{product.Name}\" (available: {product.Quantity}, requested: {item.Quantity})"
                    });
                }

                var subtotal = product.Price * item.Quantity;
                total += subtotal;

                sale.Items.Add(new SaleItem
                {
                    SaleId = sale.Id,
                    ProductId = product.Id,
                    Quantity = item.Quantity,
                    UnitPrice = product.Price,
                    Subtotal = subtotal
                });

                product.Quantity -= item.Quantity;
                product.UpdatedAt = DateTime.UtcNow;
            }

            sale.Total = total;
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            var refreshed = await _db.Sales
                .Include(s => s.Items).ThenInclude(i => i.Product)
                .FirstAsync(s => s.Id == sale.Id);

            return Ok(MapSaleWithProductNames(refreshed));
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var sale = await _db.Sales.Include(s => s.Items).FirstOrDefaultAsync(s => s.Id == id);
        if (sale is null) return NotFound(new { error = "Sale not found" });

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            foreach (var item in sale.Items)
            {
                var product = await _db.Products.FindAsync(item.ProductId);
                if (product is not null) product.Quantity += item.Quantity;
            }

            _db.Sales.Remove(sale); // cascades to items
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return Ok(new { message = "Sale deleted and stock restored", id });
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    private static object MapSale(Sale s) => new
    {
        id = s.Id,
        total = s.Total,
        user_id = s.UserId,
        sale_date = s.SaleDate.ToString("yyyy-MM-dd HH:mm:ss"),
        items = s.Items.Select(i => new
        {
            id = i.Id,
            sale_id = i.SaleId,
            product_id = i.ProductId,
            quantity = i.Quantity,
            unit_price = i.UnitPrice,
            subtotal = i.Subtotal
        }).ToList()
    };

    private static object MapSaleWithProductNames(Sale s) => new
    {
        id = s.Id,
        total = s.Total,
        user_id = s.UserId,
        sale_date = s.SaleDate.ToString("yyyy-MM-dd HH:mm:ss"),
        items = s.Items.Select(i => new
        {
            id = i.Id,
            sale_id = i.SaleId,
            product_id = i.ProductId,
            product_name = i.Product?.Name ?? string.Empty,
            quantity = i.Quantity,
            unit_price = i.UnitPrice,
            subtotal = i.Subtotal
        }).ToList()
    };
}
