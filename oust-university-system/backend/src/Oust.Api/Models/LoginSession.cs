namespace Oust.Api.Models;

/// <summary>
/// جلسة دخول محفوظة في قاعدة البيانات (شيت LoginSessions).
/// التوكن نفسه مش بيتخزن — بيتخزن معرّفه (jti) بس، وعنوان الـIP والـUser-Agent مشفّرين.
/// </summary>
public class LoginSession
{
    public int Id { get; set; }
    public int UserId { get; set; }

    /// <summary>معرّف التوكن (JWT jti) — مش التوكن نفسه.</summary>
    public string TokenJti { get; set; } = string.Empty;

    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow;
    public DateTime? RevokedAt { get; set; }

    /// <summary>مشفّر بـAES قبل ما يتكتب في الشيت.</summary>
    public string IpAddress { get; set; } = string.Empty;

    /// <summary>مشفّر بـAES قبل ما يتكتب في الشيت.</summary>
    public string UserAgent { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
