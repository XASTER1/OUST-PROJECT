using Oust.Api.DataStructures;

namespace Oust.Api.Services;

/// <summary>
/// دليل الجلسات النشطة: توكن الجلسة ← بيانات المستخدم، مبني على HashTable اللي كتبناها.
/// بيتعمّر عند تسجيل الدخول، وبيتقرأ في SignalR عشان نعرف مين بيبعت الرسالة،
/// وفي لوحة الإدارة لعرض الجلسات النشطة.
///
/// التعقيد: Add/TryGet/Remove متوسط O(1) · List O(n) · المساحة O(sessions)
/// </summary>
public class SessionDirectory
{
    public sealed record SessionInfo(
        int UserId,
        string Username,
        string FullName,
        string Role,
        int? FacultyId,
        int? LevelId,
        DateTime LoginAt);

    private readonly HashTable<string, SessionInfo> _sessions = new(101);

    public int Count => _sessions.Count;
    public int BucketCount => _sessions.BucketCount;
    public double LoadFactor => _sessions.LoadFactor;
    public int RehashCount => _sessions.RehashCount;

    /// <summary>متوسط O(1).</summary>
    public void Add(string token, SessionInfo info) => _sessions.Put(token, info);

    /// <summary>متوسط O(1).</summary>
    public bool TryGet(string token, out SessionInfo info) => _sessions.TryGet(token, out info);

    public bool Remove(string token) => _sessions.Remove(token);

    /// <summary>عرض الجلسات بدون كشف التوكن نفسه — O(n).</summary>
    public IEnumerable<object> List() =>
        _sessions.Keys().Select(token => (object)new
        {
            tokenPreview = token.Length <= 12 ? "…" : token.Substring(0, 6) + "…" + token.Substring(token.Length - 4),
            info = _sessions.TryGet(token, out var info) ? info : null
        }).ToList();
}
