namespace Oust.Api.Services;

/// <summary>
/// حد لمحاولات الدخول: عدد محاولات فاشلة لكل اسم مستخدم ولكل IP في نافذة زمنية،
/// وبعدها قفل مؤقت بيتفك لوحده. كله في الذاكرة (عملية واحدة) لأن النظام بيشتغل نسخة واحدة،
/// والقفل مش بيتخزن في الملف — يعني إعادة تشغيل الخدمة بتفك أي قفل، وده مقصود عشان محدش يتقفل للأبد.
/// </summary>
public sealed class LoginThrottle
{
    // 10 محاولات فاشلة للاسم الواحد في 15 دقيقة ← قفل دقيقتين.
    // و100 محاولة فاشلة من نفس الـIP ← قفل 5 دقايق.
    // الأرقام دي متظبطة عشان الحماية تفضل حقيقية من غير ما تقفل قاعة مناقشة كاملة:
    // في المناقشة أكتر من شخص بيدخل من نفس شبكة الكلية في دقايق، وطبيعي حد يغلط في الباسورد.
    private const int UserMaxFailures = 10;
    private const int IpMaxFailures = 100;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan UserLock = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan IpLock = TimeSpan.FromMinutes(5);

    private sealed class Entry
    {
        public int Failures;
        public DateTime FirstFailureUtc;
        public DateTime LockedUntilUtc;
    }

    private readonly object _gate = new();
    private readonly Dictionary<string, Entry> _byUser = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Entry> _byIp = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>هل الحساب أو الـIP مقفول دلوقتي؟ بيرجّع المدة الباقية لو مقفول.</summary>
    public TimeSpan? RemainingLock(string username, string? ip)
    {
        lock (_gate)
        {
            var now = DateTime.UtcNow;
            var worst = TimeSpan.Zero;

            if (username.Length > 0 && _byUser.TryGetValue(username, out var u) && u.LockedUntilUtc > now)
                worst = u.LockedUntilUtc - now;

            if (!string.IsNullOrEmpty(ip) && _byIp.TryGetValue(ip, out var e) && e.LockedUntilUtc > now)
            {
                var left = e.LockedUntilUtc - now;
                if (left > worst) worst = left;
            }

            return worst > TimeSpan.Zero ? worst : null;
        }
    }

    /// <summary>تسجيل محاولة فاشلة، وبيبدأ القفل لما العدد يوصل للحد.</summary>
    public void RecordFailure(string username, string? ip)
    {
        lock (_gate)
        {
            Bump(_byUser, username, UserMaxFailures, UserLock);
            if (!string.IsNullOrEmpty(ip)) Bump(_byIp, ip!, IpMaxFailures, IpLock);
        }
    }

    /// <summary>دخول ناجح: بيتصفّر عدّاد الاسم (والـIP لو مش مقفول).</summary>
    public void RecordSuccess(string username, string? ip)
    {
        lock (_gate)
        {
            _byUser.Remove(username);
            if (!string.IsNullOrEmpty(ip) && _byIp.TryGetValue(ip!, out var e) && e.LockedUntilUtc <= DateTime.UtcNow)
                _byIp.Remove(ip!);
        }
    }

    private static void Bump(Dictionary<string, Entry> map, string key, int max, TimeSpan lockFor)
    {
        var now = DateTime.UtcNow;
        if (!map.TryGetValue(key, out var entry) || now - entry.FirstFailureUtc > Window)
        {
            entry = new Entry { FirstFailureUtc = now };
            map[key] = entry;
        }

        entry.Failures++;
        if (entry.Failures >= max)
        {
            entry.LockedUntilUtc = now + lockFor;
            entry.Failures = 0;
            entry.FirstFailureUtc = now;
        }
    }
}
