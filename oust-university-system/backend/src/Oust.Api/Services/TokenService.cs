using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Oust.Api.Models;

namespace Oust.Api.Services;

public class JwtOptions
{
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "oust-api";
    public string Audience { get; set; } = "oust-client";
    public int ExpiryHours { get; set; } = 12;
}

/// <summary>نتيجة إنشاء التوكن: التوكن نفسه + معرّفه (jti) + وقت الانتهاء، عشان الجلسة تتسجل في قاعدة البيانات.</summary>
public sealed record TokenResult(string Token, string Jti, DateTime ExpiresAt);

/// <summary>إنشاء توكن JWT فيه الدور والكلية والفرقة، عشان الـauthorization يشتغل على السيرفر.</summary>
public class TokenService
{
    private readonly JwtOptions _options;

    public TokenService(JwtOptions options) => _options = options;

    public TokenResult CreateToken(AppUser user)
    {
        var jti = Guid.NewGuid().ToString("N");
        var expires = DateTime.UtcNow.AddHours(_options.ExpiryHours);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, jti),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, user.Role.ToString()),
            new("fullName", user.FullName ?? string.Empty),
            new("facultyId", user.FacultyId?.ToString() ?? string.Empty),
            new("levelId", user.LevelId?.ToString() ?? string.Empty)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expires,
            signingCredentials: credentials);

        return new TokenResult(new JwtSecurityTokenHandler().WriteToken(token), jti, expires);
    }
}
