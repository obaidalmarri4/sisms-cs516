const express = require('express');
const { body, param, query } = require('express-validator');
const db = require('../db/database');
const { requireAuth } = require('../middleware/auth');
const { handleValidation } = require('../middleware/validate');

const router = express.Router();

router.use(requireAuth);

router.get('/', (req, res) => {
  const products = db.prepare('SELECT * FROM products ORDER BY id DESC').all();
  res.json(products);
});

router.get(
  '/search',
  [query('q').isString().trim().notEmpty().withMessage('Query "q" is required')],
  handleValidation,
  (req, res) => {
    const q = req.query.q;
    const idMatch = /^\d+$/.test(q) ? Number(q) : -1;
    const rows = db
      .prepare(
        `SELECT * FROM products
         WHERE id = ? OR name LIKE ?
         ORDER BY id DESC`
      )
      .all(idMatch, `%${q}%`);
    res.json(rows);
  }
);

router.get(
  '/:id',
  [param('id').isInt({ min: 1 })],
  handleValidation,
  (req, res) => {
    const product = db.prepare('SELECT * FROM products WHERE id = ?').get(req.params.id);
    if (!product) return res.status(404).json({ error: 'Product not found' });
    res.json(product);
  }
);

router.post(
  '/',
  [
    body('name').isString().trim().notEmpty().withMessage('Name is required'),
    body('category').optional().isString().trim(),
    body('supplier').optional().isString().trim(),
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

router.put(
  '/:id',
  [
    param('id').isInt({ min: 1 }),
    body('name').optional().isString().trim().notEmpty(),
    body('category').optional().isString().trim(),
    body('supplier').optional().isString().trim(),
    body('price').optional().isFloat({ min: 0 }),
    body('quantity').optional().isInt({ min: 0 }),
    body('low_stock_threshold').optional().isInt({ min: 0 })
  ],
  handleValidation,
  (req, res) => {
    const existing = db.prepare('SELECT * FROM products WHERE id = ?').get(req.params.id);
    if (!existing) return res.status(404).json({ error: 'Product not found' });

    const updated = { ...existing, ...req.body, updated_at: new Date().toISOString() };
    db.prepare(
      `UPDATE products
       SET name = ?, category = ?, supplier = ?, price = ?, quantity = ?, low_stock_threshold = ?, updated_at = ?
       WHERE id = ?`
    ).run(
      updated.name,
      updated.category,
      updated.supplier,
      updated.price,
      updated.quantity,
      updated.low_stock_threshold,
      updated.updated_at,
      req.params.id
    );

    res.json(db.prepare('SELECT * FROM products WHERE id = ?').get(req.params.id));
  }
);

router.delete(
  '/:id',
  [param('id').isInt({ min: 1 })],
  handleValidation,
  (req, res) => {
    const id = Number(req.params.id);
    const existing = db.prepare('SELECT id FROM products WHERE id = ?').get(id);
    if (!existing) return res.status(404).json({ error: 'Product not found' });

    const used = db.prepare('SELECT COUNT(*) AS n FROM sale_items WHERE product_id = ?').get(id);
    if (used.n > 0) {
      return res.status(400).json({
        error: `Cannot delete product: it appears in ${used.n} sale record(s). Delete those sales first.`
      });
    }

    db.prepare('DELETE FROM products WHERE id = ?').run(id);
    res.json({ message: 'Product deleted', id });
  }
);

module.exports = router;
