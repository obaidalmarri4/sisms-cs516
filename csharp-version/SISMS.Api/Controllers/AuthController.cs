using Microsoft.AspNetCore.Mvc;
using SISMS.Api.Data;
using SISMS.Api.DTOs;
using SISMS.Api.Services;

namespace SISMS.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly SismsDbContext _db;
    private readonly JwtService _jwt;

    public AuthController(SismsDbContext db, JwtService jwt)
    {
        _db = db;
        _jwt = jwt;
    }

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
}
