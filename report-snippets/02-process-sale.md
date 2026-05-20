# Function Comparison 2 — Process Sale (with automatic stock deduction)

This is the **most paradigm-revealing** function in the system. It must:
1. Validate that every requested product has enough stock.
2. Create a sale record.
3. Insert each line item with frozen `unit_price` and computed `subtotal`.
4. Decrement product stock atomically.
5. **Roll back the whole thing** if any step fails (e.g., partial stock failure).

---

## C# / ASP.NET Core implementation

`Controllers/SalesController.cs`

```csharp
[HttpPost]
public async Task<IActionResult> Create([FromBody] SaleCreateDto dto)
{
    if (!ModelState.IsValid) return ValidationProblem(ModelState);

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
                return NotFound(new { error = $"Product {item.ProductId} not found" });
            if (product.Quantity < item.Quantity)
                return BadRequest(new {
                    error = $"Insufficient stock for \"{product.Name}\""
                });

            var subtotal = product.Price * item.Quantity;
            total += subtotal;

            sale.Items.Add(new SaleItem
            {
                ProductId = product.Id,
                Quantity = item.Quantity,
                UnitPrice = product.Price,
                Subtotal = subtotal
            });

            product.Quantity -= item.Quantity;     // EF tracks this change
        }

        sale.Total = total;
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        // ...
    }
    catch
    {
        await tx.RollbackAsync();
        throw;
    }
}
```

## JavaScript / Node.js + Express implementation

`routes/sales.js`

```javascript
router.post('/',
  [body('items').isArray({ min: 1 }), ...],
  handleValidation,
  (req, res) => {
    const { items } = req.body;
    const userId = req.user.id;

    const createSale = db.transaction((items) => {
      let total = 0;
      const prepared = [];

      for (const item of items) {
        const product = db.prepare('SELECT * FROM products WHERE id = ?').get(item.product_id);
        if (!product) throw { status: 404, message: `Product ${item.product_id} not found` };
        if (product.quantity < item.quantity) {
          throw {
            status: 400,
            message: `Insufficient stock for "${product.name}"`
          };
        }
        const subtotal = product.price * item.quantity;
        total += subtotal;
        prepared.push({ product, subtotal, qty: item.quantity });
      }

      const saleInfo = db.prepare('INSERT INTO sales (total, user_id) VALUES (?, ?)')
        .run(total, userId);
      const saleId = saleInfo.lastInsertRowid;

      for (const p of prepared) {
        db.prepare(`INSERT INTO sale_items (sale_id, product_id, quantity, unit_price, subtotal)
                    VALUES (?, ?, ?, ?, ?)`)
          .run(saleId, p.product.id, p.qty, p.product.price, p.subtotal);

        db.prepare('UPDATE products SET quantity = quantity - ? WHERE id = ?')
          .run(p.qty, p.product.id);
      }

      return saleId;
    });

    try {
      const saleId = createSale(items);
      res.status(201).json(loadSaleWithItems(saleId));
    } catch (err) {
      if (err.status) return res.status(err.status).json({ error: err.message });
      throw err;
    }
  }
);
```

---

## Side-by-side comparison

| Aspect | C# / ASP.NET Core | JavaScript / Node.js |
|--------|-------------------|----------------------|
| **Transaction declaration** | `await _db.Database.BeginTransactionAsync()` — explicit lifecycle (`try`/`commit`/`rollback`) | `db.transaction(fn)` — wraps a function; rollback happens automatically if the function throws |
| **State tracking** | EF Core tracks `product.Quantity -= item.Quantity` and emits an UPDATE on `SaveChanges()` | Caller writes the SQL UPDATE explicitly |
| **Error propagation** | `throw` inside the `try` block → catch → `RollbackAsync()` | `throw {status, message}` inside the transaction function → SQLite auto-rolls back, caller maps status codes |
| **Concurrency model** | `async`/`await` — non-blocking; DB calls return `Task<T>` | Synchronous (`better-sqlite3` blocks the event loop briefly — fine for small workloads) |
| **Atomicity guarantee** | EF wraps the SQL transaction; SQLite is the underlying engine | better-sqlite3 wraps the SQL transaction natively |
| **Object lifecycle** | New `Sale` is added to `DbContext`, items appended to its `Items` collection — EF figures out FKs | Explicit two-phase: insert `sales` row first to get `saleId`, then loop to insert `sale_items` with that FK |
| **Lines of code (handler)** | ~38 lines (incl. try/catch/return wiring) | ~36 lines (incl. transaction function) |

## Paradigm insight

This function shows the core OOP vs. event-driven trade-off most clearly:

- **C# treats the sale as an object graph.** You mutate properties on tracked entities, and the framework figures out which SQL statements need to be sent. The OO mental model says: "set up the object state, then save."
- **JavaScript treats the sale as a sequence of operations.** Each SQL statement is written explicitly. The model is: "do these steps in order, and if any throws, the whole sequence undoes."

Neither is intrinsically better. EF's abstraction is cleaner for object-graph mutations but can hide N+1 queries and unintended updates. The explicit JS approach is harder to refactor but gives you exact control over which queries run when — valuable for tight transactional code paths like this one.
