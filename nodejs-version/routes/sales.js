const express = require('express');
const { body, param } = require('express-validator');
const db = require('../db/database');
const { requireAuth } = require('../middleware/auth');
const { handleValidation } = require('../middleware/validate');

const router = express.Router();

router.use(requireAuth);

function loadSaleWithItems(saleId) {
  const sale = db.prepare('SELECT * FROM sales WHERE id = ?').get(saleId);
  if (!sale) return null;
  sale.items = db
    .prepare(
      `SELECT si.*, p.name AS product_name
       FROM sale_items si
       JOIN products p ON p.id = si.product_id
       WHERE si.sale_id = ?`
    )
    .all(saleId);
  return sale;
}

router.get('/', (req, res) => {
  const sales = db.prepare('SELECT * FROM sales ORDER BY id DESC').all();
  for (const s of sales) {
    s.items = db.prepare('SELECT * FROM sale_items WHERE sale_id = ?').all(s.id);
  }
  res.json(sales);
});

router.get(
  '/:id',
  [param('id').isInt({ min: 1 })],
  handleValidation,
  (req, res) => {
    const sale = loadSaleWithItems(Number(req.params.id));
    if (!sale) return res.status(404).json({ error: 'Sale not found' });
    res.json(sale);
  }
);

router.post(
  '/',
  [
    body('items').isArray({ min: 1 }).withMessage('At least one item is required'),
    body('items.*.product_id').isInt({ min: 1 }),
    body('items.*.quantity').isInt({ min: 1 })
  ],
  handleValidation,
  (req, res) => {
    const { items } = req.body;
    const userId = req.user.id;

    // Transaction: validate stock, decrement inventory, insert sale and items.
    const createSale = db.transaction((items) => {
      let total = 0;
      const prepared = [];

      for (const item of items) {
        const product = db.prepare('SELECT * FROM products WHERE id = ?').get(item.product_id);
        if (!product) {
          throw { status: 404, message: `Product ${item.product_id} not found` };
        }
        if (product.quantity < item.quantity) {
          throw {
            status: 400,
            message: `Insufficient stock for "${product.name}" (available: ${product.quantity}, requested: ${item.quantity})`
          };
        }
        const subtotal = product.price * item.quantity;
        total += subtotal;
        prepared.push({ product, subtotal, qty: item.quantity });
      }

      const saleInfo = db
        .prepare('INSERT INTO sales (total, user_id) VALUES (?, ?)')
        .run(total, userId);
      const saleId = saleInfo.lastInsertRowid;

      for (const p of prepared) {
        db.prepare(
          `INSERT INTO sale_items (sale_id, product_id, quantity, unit_price, subtotal)
           VALUES (?, ?, ?, ?, ?)`
        ).run(saleId, p.product.id, p.qty, p.product.price, p.subtotal);

        db.prepare('UPDATE products SET quantity = quantity - ? WHERE id = ?').run(
          p.qty,
          p.product.id
        );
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

router.put(
  '/:id',
  [
    param('id').isInt({ min: 1 }),
    body('items').isArray({ min: 1 }),
    body('items.*.product_id').isInt({ min: 1 }),
    body('items.*.quantity').isInt({ min: 1 })
  ],
  handleValidation,
  (req, res) => {
    const saleId = Number(req.params.id);
    const sale = db.prepare('SELECT * FROM sales WHERE id = ?').get(saleId);
    if (!sale) return res.status(404).json({ error: 'Sale not found' });

    const updateSale = db.transaction((items) => {
      // Restore stock from existing items
      const oldItems = db.prepare('SELECT * FROM sale_items WHERE sale_id = ?').all(saleId);
      for (const oi of oldItems) {
        db.prepare('UPDATE products SET quantity = quantity + ? WHERE id = ?').run(
          oi.quantity,
          oi.product_id
        );
      }
      db.prepare('DELETE FROM sale_items WHERE sale_id = ?').run(saleId);

      // Validate and apply new items
      let total = 0;
      for (const item of items) {
        const product = db.prepare('SELECT * FROM products WHERE id = ?').get(item.product_id);
        if (!product) throw { status: 404, message: `Product ${item.product_id} not found` };
        if (product.quantity < item.quantity) {
          throw {
            status: 400,
            message: `Insufficient stock for "${product.name}" (available: ${product.quantity}, requested: ${item.quantity})`
          };
        }
        const subtotal = product.price * item.quantity;
        total += subtotal;

        db.prepare(
          `INSERT INTO sale_items (sale_id, product_id, quantity, unit_price, subtotal)
           VALUES (?, ?, ?, ?, ?)`
        ).run(saleId, product.id, item.quantity, product.price, subtotal);

        db.prepare('UPDATE products SET quantity = quantity - ? WHERE id = ?').run(
          item.quantity,
          product.id
        );
      }
      db.prepare('UPDATE sales SET total = ? WHERE id = ?').run(total, saleId);
    });

    try {
      updateSale(req.body.items);
      res.json(loadSaleWithItems(saleId));
    } catch (err) {
      if (err.status) return res.status(err.status).json({ error: err.message });
      throw err;
    }
  }
);

router.delete(
  '/:id',
  [param('id').isInt({ min: 1 })],
  handleValidation,
  (req, res) => {
    const saleId = Number(req.params.id);
    const sale = db.prepare('SELECT * FROM sales WHERE id = ?').get(saleId);
    if (!sale) return res.status(404).json({ error: 'Sale not found' });

    const deleteSale = db.transaction(() => {
      const items = db.prepare('SELECT * FROM sale_items WHERE sale_id = ?').all(saleId);
      for (const item of items) {
        db.prepare('UPDATE products SET quantity = quantity + ? WHERE id = ?').run(
          item.quantity,
          item.product_id
        );
      }
      db.prepare('DELETE FROM sales WHERE id = ?').run(saleId); // cascades to sale_items
    });

    deleteSale();
    res.json({ message: 'Sale deleted and stock restored', id: saleId });
  }
);

module.exports = router;
