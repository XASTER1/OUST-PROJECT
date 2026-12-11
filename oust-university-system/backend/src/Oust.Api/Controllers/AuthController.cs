using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oust.Api.Data;
using Oust.Api.Dtos;
using Oust.Api.Services;

namespace Oust.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly PasswordService _passwords;
    private readonly TokenService _tokens;
    private readonly SessionDirectory _sessions;

    public AuthController(AppDbContext db, PasswordService passwords, TokenService tokens, SessionDirectory sessions)
    {
        _db = db;
        _passwords = passwords;
        _tokens = tokens;
        _sessions = sessions;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { message = "اكتب الرقم الجامعي وكلمة المرور." });

        var username = request.Username.Trim();
        var user = await _db.Users
            .Include(u => u.Faculty)
            .Include(u => u.Level)
            .FirstOrDefaultAsync(u => u.Username == username);

        if (user == null)
            return Unauthorized(new { message = "الرقم الجامعي أو كلمة المرور غير صحيحة." });

        // كلمة المرور المؤقتة لكل طالب (Seed): بنطابقها ونرقّيها لـPBKDF2 أول دخول ناجح
        var verified = false;
        if (TempPasswordPolicy.IsTemporary(user.PasswordHash))
        {
            var temporary = TempPasswordPolicy.For(user.Username);
            if (string.Equals(request.Password, temporary, StringComparison.Ordinal))
            {
                user.PasswordHash = _passwords.Hash(temporary);
                user.MustChangePassword = true;
                await _db.SaveChangesAsync();
                verified = true;
            }
        }
        else
        {
            verified = _passwords.Verify(request.Password, user.PasswordHash);
        }

        if (!verified)
            return Unauthorized(new { message = "الرقم الجامعي أو كلمة المرور غير صحيحة." });

        if (!user.IsActive)
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "الحساب موقوف. راجع شؤون الطلاب." });

        var token = _tokens.CreateToken(user);

        // دليل الجلسات مبني على HashTable: توكن ← مستخدم (متوسط O(1))
        _sessions.Add(token, new SessionDirectory.SessionInfo(
            user.Id, user.Username, user.FullName, user.Role.ToString(),
            user.FacultyId, user.LevelId, DateTime.UtcNow));

        return Ok(new LoginResponse
        {
            Token = token,
            User = Mappers.ToUserDto(user)
        });
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me()
    {
        var user = await _db.Users
            .Include(u => u.Faculty)
            .Include(u => u.Level)
            .FirstOrDefaultAsync(u => u.Id == User.GetUserId());

        if (user == null) return Unauthorized();
        return Ok(Mappers.ToUserDto(user));
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 8)
            return BadRequest(new { message = "كلمة المرور الجديدة لازم 8 حروف على الأقل." });

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == User.GetUserId());
        if (user == null) return Unauthorized();

        if (!_passwords.Verify(request.CurrentPassword ?? string.Empty, user.PasswordHash))
            return BadRequest(new { message = "كلمة المرور الحالية غير صحيحة." });

        user.PasswordHash = _passwords.Hash(request.NewPassword);
        user.MustChangePassword = false;
        await _db.SaveChangesAsync();

        return Ok(new { ok = true });
    }
}
