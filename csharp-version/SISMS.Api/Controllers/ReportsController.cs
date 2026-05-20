using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SISMS.Api.Data;

namespace SISMS.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly SismsDbContext _db;

    public ReportsController(SismsDbContext db) => _db = db;

    [HttpGet("daily")]
    public async Task<IActionResult> Daily([FromQuery] string? date)
    {
        var targetDate = string.IsNullOrEmpty(date)
            ? DateTime.UtcNow.Date
            : DateTime.Parse(date).Date;

        var startUtc = DateTime.SpecifyKind(targetDate, DateTimeKind.Utc);
        var endUtc = startUtc.AddDays(1);

        var sales = await _db.Sales
            .Where(s => s.SaleDate >= startUtc && s.SaleDate < endUtc)
            .OrderByDescending(s => s.Id)
            .ToListAsync();

        var lowStock = await _db.Products
            .Where(p => p.Quantity <= p.LowStockThreshold)
            .OrderBy(p => p.Quantity)
            .ToListAsync();

        return Ok(new
        {
            date = targetDate.ToString("yyyy-MM-dd"),
            sales_count = sales.Count,
            revenue = sales.Sum(s => s.Total),
            sales = sales.Select(s => new
            {
                id = s.Id,
                total = s.Total,
                user_id = s.UserId,
                sale_date = s.SaleDate.ToString("yyyy-MM-dd HH:mm:ss")
            }),
            low_stock_products = lowStock.Select(p => new
            {
                id = p.Id,
                name = p.Name,
                quantity = p.Quantity,
                low_stock_threshold = p.LowStockThreshold
            })
        });
    }

    [HttpGet("monthly")]
    public async Task<IActionResult> Monthly([FromQuery] string? month)
    {
        var (year, mon) = string.IsNullOrEmpty(month)
            ? (DateTime.UtcNow.Year, DateTime.UtcNow.Month)
            : (int.Parse(month.Split('-')[0]), int.Parse(month.Split('-')[1]));

        var startUtc = new DateTime(year, mon, 1, 0, 0, 0, DateTimeKind.Utc);
        var endUtc = startUtc.AddMonths(1);

        var sales = await _db.Sales
            .Where(s => s.SaleDate >= startUtc && s.SaleDate < endUtc)
            .ToListAsync();

        var dailyBreakdown = sales
            .GroupBy(s => s.SaleDate.Date)
            .Select(g => new
            {
                day = g.Key.ToString("yyyy-MM-dd"),
                sales_count = g.Count(),
                revenue = g.Sum(s => s.Total)
            })
            .OrderBy(d => d.day)
            .ToList();

        var lowStock = await _db.Products
            .Where(p => p.Quantity <= p.LowStockThreshold)
            .OrderBy(p => p.Quantity)
            .ToListAsync();

        return Ok(new
        {
            month = $"{year:D4}-{mon:D2}",
            sales_count = sales.Count,
            revenue = sales.Sum(s => s.Total),
            daily_breakdown = dailyBreakdown,
            low_stock_products = lowStock.Select(p => new
            {
                id = p.Id,
                name = p.Name,
                quantity = p.Quantity,
                low_stock_threshold = p.LowStockThreshold
            })
        });
    }
}
