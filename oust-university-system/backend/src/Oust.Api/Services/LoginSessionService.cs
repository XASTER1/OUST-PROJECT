using Oust.Api.Data.Excel;
using Oust.Api.Models;

namespace Oust.Api.Services;

/// <summary>
/// كل حاجة عن الدخول بتتسجل في قاعدة البيانات (شيت LoginSessions):
/// مين دخل، إمتى، التوكن بتاعه (المعرّف بس مش التوكن)، ومن أنهي IP وجهاز، وهل الجلسة لسه شغالة.
/// </summary>
public sealed class LoginSessionService
{
    private readonly ExcelDataContext _db;

    public LoginSessionService(ExcelDataContext db) => _db = db;

    public LoginSession Start(AppUser user, TokenResult token, string ip, string userAgent)
    {
        var session = new LoginSession
        {
            UserId = user.Id,
            TokenJti = token.Jti,
            IssuedAt = DateTime.UtcNow,
            ExpiresAt = token.ExpiresAt,
            IpAddress = ip ?? string.Empty,
            UserAgent = userAgent ?? string.Empty,
            IsActive = true
        };
        _db.LoginSessions.Add(session);
        return session;
    }

    /// <summary>هل الجلسة لسه مفتوحة؟ (توكن اتلغى بالخروج ما يبقاش شغال)</summary>
    public bool IsActive(string jti)
    {
        var session = _db.LoginSessions.FirstOrDefault(s => s.TokenJti == jti);
        if (session == null) return false;          // توكن مش مسجّل أصلًا
        if (!session.IsActive) return false;        // اتقفل بالخروج
        return session.ExpiresAt > DateTime.UtcNow;
    }

    public bool Revoke(string jti)
    {
        var session = _db.LoginSessions.FirstOrDefault(s => s.TokenJti == jti && s.IsActive);
        if (session == null) return false;
        session.IsActive = false;
        session.RevokedAt = DateTime.UtcNow;
        _db.LoginSessions.Update(session);
        return true;
    }

    public IReadOnlyList<LoginSession> ForUser(int userId) =>
        _db.LoginSessions.Where(s => s.UserId == userId).OrderByDescending(s => s.IssuedAt).ToList();
}
