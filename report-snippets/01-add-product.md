# Function Comparison 1 — Add Product

This document compares how the same business operation — **adding a new product** — is implemented in C# (Object-Oriented) and JavaScript (Event-Driven / Multi-Paradigm).

---

## C# / ASP.NET Core implementation

`Controllers/ProductsController.cs`

```csharp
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
```

`DTOs/ProductDtos.cs`

```csharp
public class ProductCreateDto
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Range(0, double.MaxValue, ErrorMessage = "Price must be >= 0")]
    public double Price { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Quantity must be >= 0")]
    public int Quantity { get; set; }
    // ...
}
```

## JavaScript / Node.js + Express implementation

`routes/products.js`

```javascript
router.post(
  '/',
  [
    body('name').isString().trim().notEmpty().withMessage('Name is required'),
    body('price').isFloat({ min: 0 }).withMessage('Price must be >= 0'),
    body('quantity').isInt({ min: 0 }).withMessage('Quantity must be an integer >= 0'),
    body('low_stock_threshold').optional().isInt({ min: 0 })
  ],
  handleValidation,
  (req, res) => {
    const { name, category = '', supplier = '', price, quantity, low_stock_threshold = 5 } = req.body;
    const info = db
      .prepare(
        `INSERT INTO products (name, category, supplier, price, quantity, low_stock_threshold)
         VALUES (?, ?, ?, ?, ?, ?)`
      )
      .run(name, category, supplier, price, quantity, low_stock_threshold);
    const product = db.prepare('SELECT * FROM products WHERE id = ?').get(info.lastInsertRowid);
    res.status(201).json(product);
  }
);
```

---

## Side-by-side comparison

| Aspect | C# / ASP.NET Core | JavaScript / Node.js |
|--------|-------------------|----------------------|
| **Paradigm** | Object-Oriented + declarative attributes | Functional + middleware chain (Event-Driven) |
| **Type safety** | Compile-time: `ProductCreateDto` has strongly-typed properties | Runtime: object destructuring with no type guarantees |
| **Validation declaration** | Attributes on DTO class (`[Required]`, `[Range]`) — declarative | Validators in route definition array — imperative-style chained calls |
| **Validation execution** | Automatic via `ModelState.IsValid` before action body runs | Middleware `handleValidation` reads `validationResult(req)` |
| **DB interaction** | ORM (Entity Framework Core) — tracks objects, generates SQL | Raw SQL via `better-sqlite3` — explicit `INSERT ... VALUES (?, ...)` |
| **Async model** | `async`/`await` with `Task<IActionResult>` | Synchronous (`better-sqlite3` is sync; Express handler is sync here) |
| **Object creation** | `new Product { ... }` (object initializer) | Destructuring with defaults `const { ... = '' } = req.body` |
| **Response shape** | Returned via `CreatedAtAction` with helper `MapToResponse(...)` | Plain JSON returned with `res.json(...)` |
| **Lines of code (handler)** | ~14 lines | ~16 lines |

## Notes on paradigm differences

1. **C# encodes contracts in types.** The compiler refuses to call `Create()` with anything other than a `ProductCreateDto`. Validation rules are baked into the class definition, making the DTO the single source of truth for shape and constraints.
2. **JavaScript composes behavior through middleware.** The route definition is a *list of functions*: validators, then `handleValidation`, then the actual handler. Each piece is independent and reusable.
3. **EF Core abstracts SQL.** `_db.Products.Add(product); await _db.SaveChangesAsync();` becomes an `INSERT` at runtime. The C# code never mentions SQL syntax directly.
4. **better-sqlite3 keeps SQL explicit.** Developers write parameterised SQL and see exactly what hits the database — useful for performance tuning, harder to refactor if the schema changes.
