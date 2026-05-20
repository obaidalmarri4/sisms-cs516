# SISMS — Smart Inventory and Sales Management System

مشروع مادة **CS516 – Advanced Programming Language** | جامعة الإمام عبدالرحمن بن فيصل | الفصل الثاني 2025/2026

نظام إدارة مبيعات ومخزون يعمل بـ **server-client architecture** ويُنفّذ بلغتين برمجة من **برادايمز مختلفة**:

1. **C# / ASP.NET Core** — Object-Oriented Paradigm
2. **JavaScript / Node.js + Express** — Event-Driven / Multi-Paradigm

الإثنين يحققون **نفس الـ 14 وظيفة** ويستخدمون **نفس مخطط قاعدة بيانات SQLite** و**نفس واجهة HTML/CSS/JS**.

---

## أعضاء الفريق

| # | الاسم | الرقم الجامعي |
|---|------|--------------|
| 1 | Mazen Awadh Alsalem | 2220001790 |
| 2 | Osama Jabril Kinani | 2220006907 |
| 3 | Abdullah AL-Haddad | 2220000932 |
| 4 | Mohammed Turkestani | 2220006537 |
| 5 | Obaid Nasser Almarri | 2220002426 |

---

## هيكل المشروع

```
code/
├── csharp-version/           ← نسخة C# / ASP.NET Core (المنفذ 5100)
│   └── SISMS.Api/
│       ├── Controllers/      (AuthController, ProductsController, SalesController, ReportsController)
│       ├── Models/           (User, Product, Sale, SaleItem)
│       ├── DTOs/             (طبقة Data Transfer Objects)
│       ├── Data/             (SismsDbContext - Entity Framework Core)
│       ├── Services/         (JwtService)
│       ├── wwwroot/          (الواجهة الأمامية)
│       ├── Program.cs        (نقطة بداية التطبيق + DI + Middleware)
│       └── appsettings.json
│
├── nodejs-version/           ← نسخة Node.js + Express (المنفذ 3100)
│   ├── server.js             (نقطة بداية Express)
│   ├── routes/               (auth, products, sales, reports)
│   ├── middleware/           (auth, validate)
│   ├── db/                   (database.js, schema.sql)
│   └── public/               (الواجهة الأمامية - نفس صفحات wwwroot)
│
└── report-snippets/          ← مقتطفات للتقرير النهائي
    ├── 01-add-product.md
    ├── 02-process-sale.md
    ├── 03-generate-report.md
    ├── 04-admin-login.md
    └── 05-paradigm-comparison.md
```

---

## كيف تشغل المشروع

### بيانات الدخول الافتراضية
- Username: `admin`
- Password: `admin123`

### نسخة Node.js (المنفذ 3100)

```bash
cd nodejs-version
npm install            # أول مرة فقط
node server.js
```

افتح: <http://localhost:3100>

### نسخة C# (المنفذ 5100)

```bash
cd csharp-version/SISMS.Api
dotnet restore         # أول مرة فقط
dotnet run
```

افتح: <http://localhost:5100>

> **ملاحظة لنظام macOS:** إذا ما تثبيت .NET SDK، استخدم سكربت Microsoft الرسمي:
> ```bash
> curl -sSL https://dot.net/v1/dotnet-install.sh | bash /dev/stdin --channel 8.0 --install-dir ~/.dotnet
> export PATH="$HOME/.dotnet:$PATH"
> export DOTNET_ROOT="$HOME/.dotnet"
> ```

### تشغيل الإثنين بنفس الوقت

يقدران يشتغلان متوازي على منفذين مختلفين:
- Node.js: <http://localhost:3100>
- C#: <http://localhost:5100>

كل نسخة لها قاعدة بيانات SQLite منفصلة (`sisms.db`) لكن **بنفس المخطط**.

---

## الـ 14 وظيفة (موجودة في النسختين)

| # | الوظيفة | C# Endpoint | Node.js Endpoint |
|---|---------|-------------|------------------|
| 1 | إضافة منتج | `POST /api/products` | `POST /api/products` |
| 2 | تعديل منتج | `PUT /api/products/{id}` | `PUT /api/products/:id` |
| 3 | حذف منتج | `DELETE /api/products/{id}` | `DELETE /api/products/:id` |
| 4 | عرض المنتجات | `GET /api/products` | `GET /api/products` |
| 5 | بحث (ID أو اسم) | `GET /api/products/search?q=` | `GET /api/products/search?q=` |
| 6 | بيع جديد | `POST /api/sales` | `POST /api/sales` |
| 7 | تعديل بيع | `PUT /api/sales/{id}` | `PUT /api/sales/:id` |
| 8 | حذف بيع | `DELETE /api/sales/{id}` | `DELETE /api/sales/:id` |
| 9 | خصم تلقائي من المخزون | داخل `SalesController.Create()` | داخل `routes/sales.js` |
| 10 | تقارير يومية/شهرية | `GET /api/reports/daily`, `/monthly` | نفس المسارات |
| 11 | التحقق من المدخلات | Data Annotations + ModelState | express-validator middleware |
| 12 | تسجيل دخول الأدمن | `POST /api/auth/login` | `POST /api/auth/login` |
| 13 | RESTful API | جميع المسارات | جميع المسارات |
| 14 | معالجة الأخطاء | Exception middleware | Error handler middleware |

---

## سيناريو اختبار شامل

شغّل أي نسخة وجرّب الخطوات التالية للتأكد من أن كل الوظائف تعمل:

```bash
# 1. تسجيل دخول
TOKEN=$(curl -s -X POST http://localhost:3100/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"admin123"}' \
  | python3 -c "import sys,json;print(json.load(sys.stdin)['token'])")

# 2. إضافة منتج
curl -s -X POST http://localhost:3100/api/products \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"name":"Laptop","price":3000,"quantity":10}'

# 3. تسجيل بيع
curl -s -X POST http://localhost:3100/api/sales \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"items":[{"product_id":1,"quantity":2}]}'

# 4. عرض تقرير يومي
curl -s http://localhost:3100/api/reports/daily \
  -H "Authorization: Bearer $TOKEN"
```

> **ملاحظة:** نسخة C# تستخدم `productId` (camelCase) في الـ body بدل `product_id`.

### حالات الخطأ (للتحقق من validation)

```bash
# سعر سالب → 400 Bad Request
curl -s -X POST http://localhost:3100/api/products \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"name":"Bad","price":-50,"quantity":10}'

# بيع كمية أكبر من المخزون → 400 Bad Request
curl -s -X POST http://localhost:3100/api/sales \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"items":[{"product_id":1,"quantity":9999}]}'

# كلمة سر خطأ → 401 Unauthorized
curl -s -X POST http://localhost:3100/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"wrong"}'
```

---

## للتقرير النهائي

كل ملف في `report-snippets/` يحتوي على:
- **كود الدالة في C#**
- **كود الدالة في JavaScript**
- **جدول مقارنة بين الإثنين**
- **شرح اختلافات البرادايم**

استخدمها كأقسام في التقرير لاستيفاء متطلب **"Compare the implementation of the system functions in both selected programming languages (minimum 4 Functions)"**.

| ملف | يغطي |
|-----|------|
| `01-add-product.md` | إضافة منتج — OOP DTO vs functional middleware |
| `02-process-sale.md` | معالجة البيع — أهم مقارنة (transactions) |
| `03-generate-report.md` | التقارير الشهرية — LINQ vs SQL aggregation |
| `04-admin-login.md` | تسجيل الدخول — JWT في الإثنين |
| `05-paradigm-comparison.md` | المقارنة الشاملة (Syntax, Dependencies, Paradigm, Memory) |

---

## ملاحظات تقنية

- **قاعدة البيانات:** SQLite — ملف واحد، بدون سيرفر، يُبنى تلقائياً عند أول تشغيل
- **مصادقة:** JWT يُحفظ في `localStorage` ويُرسل في `Authorization: Bearer ...`
- **تشفير كلمات السر:** bcrypt (نفس الخوارزمية في النسختين)
- **CORS:** كل سيرفر يخدم واجهته الخاصة (نفس Origin) — لا حاجة لـ CORS
- **المنافذ:** Node.js على 3100، C# على 5100 — يشتغلان متوازي

---

## مخطط قاعدة البيانات

```
users          (id, username, password_hash, role, created_at)
products       (id, name, category, supplier, price, quantity, low_stock_threshold, created_at, updated_at)
sales          (id, total, user_id → users.id, sale_date)
sale_items     (id, sale_id → sales.id, product_id → products.id, quantity, unit_price, subtotal)
```
