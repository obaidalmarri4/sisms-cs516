# Function Comparison 3 — Generate Monthly Report

Generates a monthly sales summary: total revenue, number of sales, and a per-day breakdown.

---

## C# / ASP.NET Core implementation

`Controllers/ReportsController.cs`

```csharp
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

    return Ok(new
    {
        month = $"{year:D4}-{mon:D2}",
        sales_count = sales.Count,
        revenue = sales.Sum(s => s.Total),
        daily_breakdown = dailyBreakdown
    });
}
```

## JavaScript / Node.js + Express implementation

`routes/reports.js`

```javascript
router.get('/monthly', (req, res) => {
  const month = req.query.month || new Date().toISOString().slice(0, 7); // YYYY-MM

  const summary = db
    .prepare(`SELECT
        COUNT(*) AS sales_count,
        COALESCE(SUM(total), 0) AS revenue
      FROM sales
      WHERE strftime('%Y-%m', sale_date) = ?`)
    .get(month);

  const dailyBreakdown = db
    .prepare(`SELECT
        DATE(sale_date) AS day,
        COUNT(*) AS sales_count,
        SUM(total) AS revenue
      FROM sales
      WHERE strftime('%Y-%m', sale_date) = ?
      GROUP BY DATE(sale_date)
      ORDER BY day ASC`)
    .all(month);

  res.json({ month, ...summary, daily_breakdown: dailyBreakdown });
});
```

---

## Side-by-side comparison

| Aspect | C# / ASP.NET Core | JavaScript / Node.js |
|--------|-------------------|----------------------|
| **Aggregation strategy** | Fetch all rows into memory, then `GroupBy` + `Sum` via LINQ | Push aggregation into SQL: `GROUP BY DATE(sale_date)` |
| **Style of expression** | Functional/declarative chain (`.Where(...).GroupBy(...).Select(...)`) over in-memory objects | Imperative SQL string with `GROUP BY` |
| **Type safety** | LINQ expressions are strongly typed against `Sale` entity | SQL strings are untyped; columns aren't checked until runtime |
| **Performance** | Two trips: fetch sales, then group in CLR memory — fine for small data, expensive for large months | One DB call for the breakdown; aggregation runs inside SQLite |
| **Date filtering** | Inclusive/exclusive UTC bounds (`>= start && < end`) — index-friendly | `strftime('%Y-%m', sale_date) = ?` — runs a function on every row (no index help) |
| **Parsing input** | Manual `int.Parse(month.Split('-')[...])` | Direct string comparison; SQLite handles the format |
| **Date defaults** | `DateTime.UtcNow.Year/.Month` | `new Date().toISOString().slice(0, 7)` |

## Paradigm insight — LINQ vs SQL

This function highlights a core difference:

- **C# tends to pull data and process it in code** using LINQ, which composes nicely but moves work from the DB into the app process. For very large reports, this becomes a performance problem.
- **JavaScript here pushes the aggregation into SQL**, which is faster but tied to SQLite's date functions. Moving to PostgreSQL would require rewriting the SQL.

A production C# implementation would use `_db.Sales.Where(...).GroupBy(...).Select(...)` *without* `.ToListAsync()` first, so EF Core translates the LINQ into a single SQL `GROUP BY` — combining the best of both worlds. The trade-off is that complex LINQ can silently fall back to client-side evaluation, which is exactly the bug we'd want a real codebase to guard against.
