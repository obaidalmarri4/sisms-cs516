const express = require('express');
const db = require('../db/database');
const { requireAuth } = require('../middleware/auth');

const router = express.Router();

router.use(requireAuth);

router.get('/daily', (req, res) => {
  const date = req.query.date || new Date().toISOString().slice(0, 10);

  const summary = db
    .prepare(
      `SELECT
         COUNT(*) AS sales_count,
         COALESCE(SUM(total), 0) AS revenue
       FROM sales
       WHERE DATE(sale_date) = DATE(?)`
    )
    .get(date);

  const sales = db
    .prepare('SELECT * FROM sales WHERE DATE(sale_date) = DATE(?) ORDER BY id DESC')
    .all(date);

  const lowStock = db
    .prepare('SELECT * FROM products WHERE quantity <= low_stock_threshold ORDER BY quantity ASC')
    .all();

  res.json({ date, ...summary, sales, low_stock_products: lowStock });
});

router.get('/monthly', (req, res) => {
  const month = req.query.month || new Date().toISOString().slice(0, 7); // YYYY-MM

  const summary = db
    .prepare(
      `SELECT
         COUNT(*) AS sales_count,
         COALESCE(SUM(total), 0) AS revenue
       FROM sales
       WHERE strftime('%Y-%m', sale_date) = ?`
    )
    .get(month);

  const dailyBreakdown = db
    .prepare(
      `SELECT
         DATE(sale_date) AS day,
         COUNT(*) AS sales_count,
         SUM(total) AS revenue
       FROM sales
       WHERE strftime('%Y-%m', sale_date) = ?
       GROUP BY DATE(sale_date)
       ORDER BY day ASC`
    )
    .all(month);

  const lowStock = db
    .prepare('SELECT * FROM products WHERE quantity <= low_stock_threshold ORDER BY quantity ASC')
    .all();

  res.json({ month, ...summary, daily_breakdown: dailyBreakdown, low_stock_products: lowStock });
});

module.exports = router;
