using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using SISMS.Api.Models;

namespace SISMS.Api.Services;

public class JwtService
{
    private readonly string _secret;
    private readonly int _expiresHours;

    public JwtService(IConfiguration config)
    {
        _secret = config["Jwt:Secret"] ?? "sisms-dev-secret-change-in-production-must-be-long-enough";
        _expiresHours = int.TryParse(config["Jwt:ExpiresHours"], out var h) ? h : 8;
    }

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

    public string Secret => _secret;
}
