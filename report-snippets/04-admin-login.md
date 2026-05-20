# Function Comparison 4 — Admin Login (JWT issuance)

Authenticates an administrator's username and password, issues a signed JWT for subsequent API calls.

---

## C# / ASP.NET Core implementation

`Controllers/AuthController.cs`

```csharp
[HttpPost("login")]
public IActionResult Login([FromBody] LoginRequest dto)
{
    if (!ModelState.IsValid) return ValidationProblem(ModelState);

    var user = _db.Users.FirstOrDefault(u => u.Username == dto.Username);
    if (user is null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
    {
        return Unauthorized(new { error = "Invalid username or password" });
    }

    var token = _jwt.GenerateToken(user);
    return Ok(new LoginResponse(token, new UserInfo(user.Id, user.Username, user.Role)));
}
```

`Services/JwtService.cs`

```csharp
public string GenerateToken(User user)
{
    var claims = new[]
    {
        new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Name, user.Username),
        new Claim(ClaimTypes.Role, user.Role)
    };

    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

    var token = new JwtSecurityToken(
        claims: claims,
        expires: DateTime.UtcNow.AddHours(_expiresHours),
        signingCredentials: creds
    );

    return new JwtSecurityTokenHandler().WriteToken(token);
}
```

## JavaScript / Node.js + Express implementation

`routes/auth.js`

```javascript
router.post(
  '/login',
  [
    body('username').isString().trim().notEmpty().withMessage('Username is required'),
    body('password').isString().notEmpty().withMessage('Password is required')
  ],
  handleValidation,
  (req, res) => {
    const { username, password } = req.body;
    const user = db.prepare('SELECT * FROM users WHERE username = ?').get(username);

    if (!user || !bcrypt.compareSync(password, user.password_hash)) {
      return res.status(401).json({ error: 'Invalid username or password' });
    }

    const token = signToken({ id: user.id, username: user.username, role: user.role });
    res.json({
      token,
      user: { id: user.id, username: user.username, role: user.role }
    });
  }
);
```

`middleware/auth.js`

```javascript
const jwt = require('jsonwebtoken');
const JWT_SECRET = process.env.JWT_SECRET || 'sisms-dev-secret-change-in-production';

function signToken(payload) {
  return jwt.sign(payload, JWT_SECRET, { expiresIn: '8h' });
}
```

---

## Side-by-side comparison

| Aspect | C# / ASP.NET Core | JavaScript / Node.js |
|--------|-------------------|----------------------|
| **Password hashing** | `BCrypt.Net.BCrypt.Verify(input, hash)` — same algorithm | `bcrypt.compareSync(input, hash)` — same algorithm, different package |
| **JWT library** | `System.IdentityModel.Tokens.Jwt` (built into .NET ecosystem) | `jsonwebtoken` npm package |
| **Claims model** | Strongly-typed `Claim` objects with predefined names (`ClaimTypes.NameIdentifier`, etc.) | Plain object payload `{ id, username, role }` — no naming convention enforced |
| **Token assembly** | Multi-line: build claims → build key → build credentials → build token → serialize | Single call: `jwt.sign(payload, secret, { expiresIn })` |
| **Configuration** | `IConfiguration` injected (constructor) — reads `appsettings.json` | `process.env.JWT_SECRET` with a literal fallback |
| **Validation declaration** | `[Required]` attributes on `LoginRequest` record | `body('username').isString().notEmpty()` chained validators |
| **Type definition of request** | C# `record LoginRequest(string Username, string Password)` — one line | Destructured at runtime: `const { username, password } = req.body` |
| **Lines of code (handler)** | ~12 lines (handler) + ~25 (`JwtService`) | ~17 lines (handler + middleware) |

## Paradigm insight — Same algorithm, different layering

Both implementations do the *exact same cryptographic work* (BCrypt verify → JWT sign with HMAC-SHA256). The differences are entirely about **how the language and framework structure the code**:

1. **C# pushes JWT construction into a dedicated service.** `JwtService` is registered as a singleton in DI, injected into `AuthController`, and the controller stays tiny. This is idiomatic OOP/SOLID: single responsibility, dependency inversion.
2. **JavaScript co-locates everything in middleware files.** `signToken` lives in `middleware/auth.js` and is exported as a function. Reuse comes from `require(...)`, not from a DI container.
3. **C# claims are typed.** You can't typo `ClaimTypes.Role` — the compiler catches it. JavaScript will happily sign `{ rol: 'admin' }` and you'll discover the bug at request time.
4. **JS configuration is more permissive.** `process.env.JWT_SECRET` with a fallback works without setup, but also makes it too easy to ship the literal `"sisms-dev-secret"` to production. ASP.NET's `IConfiguration` makes the wiring more visible.

These differences flow naturally from the paradigms: C# (object-oriented) reaches for a service class and DI; JavaScript (event-driven, multi-paradigm) reaches for middleware and module exports.
