using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oust.Api.Data.Excel;
using Oust.Api.Dtos;
using Oust.Api.Models;
using Oust.Api.Services;

namespace Oust.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly ExcelDataContext _db;
    private readonly PasswordService _passwords;
    private readonly TokenService _tokens;
    private readonly SessionDirectory _sessions;
    private readonly LoginSessionService _loginSessions;
    private readonly LoginThrottle _throttle;

    public AuthController(ExcelDataContext db, PasswordService passwords, TokenService tokens,
        SessionDirectory sessions, LoginSessionService loginSessions, LoginThrottle throttle)
    {
        _throttle = throttle;
        _db = db;
        _passwords = passwords;
        _tokens = tokens;
        _sessions = sessions;
        _loginSessions = loginSessions;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { message = "اكتب الرقم الجامعي وكلمة المرور." });

        var username = request.Username.Trim();
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();

        // قفل مؤقت بعد محاولات فاشلة كتير — قبل أي بحث في البيانات، وقبل أي رد بيفرّق بين اسم موجود وغير موجود.
        var locked = _throttle.RemainingLock(username, ip);
        if (locked.HasValue)
        {
            var seconds = (int)Math.Ceiling(locked.Value.TotalSeconds);
            Response.Headers.RetryAfter = seconds.ToString();
            return StatusCode(StatusCodes.Status429TooManyRequests, new
            {
                message = $"عدد محاولات الدخول على هذا الحساب كبير. يرجى المحاولة بعد {Math.Max(1, (int)Math.Ceiling(seconds / 60.0))} دقيقة.",
                retryAfterSeconds = seconds
            });
        }

        // الـIP: تأخير تدريجي بدل قفل — عشان شبكة كلية كاملة ما تتقفلش.
        var ipDelay = _throttle.DelayForIp(ip);
        if (ipDelay > TimeSpan.Zero) await Task.Delay(ipDelay);

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == username);

        if (user == null)
        {
            _throttle.RecordFailure(username, ip);
            return Unauthorized(new { message = "الرقم الجامعي أو كلمة المرور غير صحيحة." });
        }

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
        {
            _throttle.RecordFailure(username, ip);
            return Unauthorized(new { message = "الرقم الجامعي أو كلمة المرور غير صحيحة." });
        }

        _throttle.RecordSuccess(username, ip);

        if (!user.IsActive)
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "الحساب موقوف. راجع شؤون الطلاب." });

        var token = _tokens.CreateToken(user);

        // الجلسة بتتسجل في قاعدة البيانات (شيت LoginSessions) — التوكن نفسه مش بيتخزن، معرّفه بس.
        _loginSessions.Start(user, token, HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
            Request.Headers.UserAgent.ToString());

        // دليل الجلسات مبني على HashTable: توكن ← مستخدم (متوسط O(1))
        _sessions.Add(token.Token, new SessionDirectory.SessionInfo(
            user.Id, user.Username, user.FullName, user.Role.ToString(),
            user.FacultyId, user.LevelId, DateTime.UtcNow));

        // ملاحظة أداء: ما بنستناش حفظ الملف هنا. الحفظ بيعاد كتابة الـworkbook كله (19 ميجا)
        // تحت قفل واحد، فلو 150 مستخدم دخلوا في نفس اللحظة كل واحد كان بيستنى دوره في الحفظ.
        // الصف بقى في الذاكرة، والحفظ التلقائي بياخده في دورته الجاية (كل ثانيتين).
        return Ok(new LoginResponse
        {
            Token = token.Token,
            User = Mappers.ToUserDto(user)
        });
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me()
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == User.GetUserId());

        if (user == null) return Unauthorized();
        return Ok(Mappers.ToUserDto(user));
    }

    /// <summary>لغة الواجهة المفضّلة — بتتحفظ مع المستخدم وتُرجع مع أي تسجيل دخول.</summary>
    [Authorize]
    [HttpPost("language")]
    public async Task<IActionResult> SetLanguage([FromBody] LanguageRequest request)
    {
        var lang = (request?.Language ?? string.Empty).Trim().ToLowerInvariant();
        if (lang != "ar" && lang != "en")
            return BadRequest(new { message = "اللغة لازم تكون ar أو en." });
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == User.GetUserId());
        if (user == null) return Unauthorized();
        user.Language = lang;
        _db.Users.Update(user);
        _db.SaveChanges();
        return Ok(new { ok = true, language = lang });
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 8)
            return BadRequest(new { message = "يجب ألا تقل كلمة المرور الجديدة عن 8 أحرف." });

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == User.GetUserId());
        if (user == null) return Unauthorized();

        if (!_passwords.Verify(request.CurrentPassword ?? string.Empty, user.PasswordHash))
            return BadRequest(new { message = "كلمة المرور الحالية غير صحيحة." });

        var strength = PasswordPolicy.Check(request.NewPassword);
        if (!strength.Ok) return BadRequest(new { message = strength.Message });

        user.PasswordHash = _passwords.Hash(request.NewPassword);
        user.MustChangePassword = false;
        _db.Users.Update(user);
        await _db.SaveChangesAsync();

        // بنحفظ على القرص هنا بشكل متزامن: كلمة مرور اتغيّرت في الذاكرة بس ومش مكتوبة
        // على الملف معناها إنها هتضيع مع أول restart، فمينفعش نقول للطالب "تم".
        try
        {
            _db.Flush();
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = "تم تغيير كلمة المرور، لكن تعذّر حفظها على القرص. يرجى المحاولة مرة أخرى أو مراجعة الإدارة.", detail = ex.Message });
        }

        return Ok(new { ok = true });
    }

    /// <summary>خروج: الجلسة بتتقفل في قاعدة البيانات (LoginSessions.RevokedAt).</summary>
    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var jti = User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Jti)?.Value
                  ?? User.FindFirst("jti")?.Value;

        var revoked = jti != null && _loginSessions.Revoke(jti);
        if (revoked) await _db.SaveChangesAsync();

        return Ok(new { ok = true, revoked });
    }

    /// <summary>جلسات المستخدم الحالي من قاعدة البيانات — شفافية كاملة على عمليات الدخول.</summary>
    [Authorize]
    [HttpGet("sessions")]
    public ActionResult<object> Sessions()
    {
        var rows = _loginSessions.ForUser(User.GetUserId())
            .Select(s => new
            {
                id = s.Id,
                issuedAt = s.IssuedAt,
                expiresAt = s.ExpiresAt,
                revokedAt = s.RevokedAt,
                active = s.IsActive && s.ExpiresAt > DateTime.UtcNow,
                ip = s.IpAddress,
                device = s.UserAgent
            })
            .ToList();

        return Ok(new { count = rows.Count, sessions = rows });
    }
}

public class LanguageRequest
{
    public string Language { get; set; } = "ar";
}
