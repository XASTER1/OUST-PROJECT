namespace Oust.Api.Services;

/// <summary>
/// حد لمحاولات الدخول:
/// - لكل اسم مستخدم: عدد محاولات فاشلة في نافذة زمنية ← قفل مؤقت. ده خط الحماية الحقيقي من التخمين.
/// - لكل IP: مفيش قفل. بدلًا منه تأخير تدريجي بيزيد مع المحاولات الفاشلة، عشان حرم جامعي كامل
///   بيدخل من نفس شبكة الكلية (NAT) ما يتقفلش بسبب حد واحد أو اتنين غلطوا في الباسورد.
/// كل الأرقام بتتقرأ من الإعدادات (LoginThrottle:*)، والقيم الافتراضية هنا هي المطبّقة لو مش موجودة.
/// كله في الذاكرة (نسخة واحدة)، فإعادة التشغيل بتفك أي قفل — وده مقصود.
/// </summary>
public sealed class LoginThrottle
{
    private readonly int _userMaxFailures;
    private readonly int _ipSoftAfter;
    private readonly int _ipStepMs;
    private readonly int _ipMaxDelayMs;
    private readonly TimeSpan _window;
    private readonly TimeSpan _userLock;

    private sealed class Entry
    {
        public int Failures;
        public DateTime FirstFailureUtc;
        public DateTime LockedUntilUtc;
    }

    private readonly object _gate = new();
    private readonly Dictionary<string, Entry> _byUser = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Entry> _byIp = new(StringComparer.OrdinalIgnoreCase);

    public LoginThrottle(IConfiguration config)
    {
        var section = config.GetSection("LoginThrottle");
        _userMaxFailures = section.GetValue("UserMaxFailures", 10);
        _ipSoftAfter = section.GetValue("IpSoftDelayAfterFailures", 50);
        _ipStepMs = section.GetValue("IpDelayStepMs", 25);
        _ipMaxDelayMs = section.GetValue("IpMaxDelayMs", 2000);
        _window = TimeSpan.FromMinutes(section.GetValue("WindowMinutes", 15));
        _userLock = TimeSpan.FromMinutes(section.GetValue("UserLockMinutes", 2));
    }

    /// <summary>هل الاسم مقفول دلوقتي؟ (الـIP مش بيتقفل خالص)</summary>
    public TimeSpan? RemainingLock(string username, string? ip)
    {
        lock (_gate)
        {
            if (username.Length > 0 && _byUser.TryGetValue(username, out var u) && u.LockedUntilUtc > DateTime.UtcNow)
                return u.LockedUntilUtc - DateTime.UtcNow;
            return null;
        }
    }

    /// <summary>تأخير تدريجي للـIP: بيبدأ بعد عدد محاولات فاشلة، وبيزيد خطوة لكل محاولة، بسقف.</summary>
    public TimeSpan DelayForIp(string? ip)
    {
        if (string.IsNullOrEmpty(ip)) return TimeSpan.Zero;
        lock (_gate)
        {
            if (!_byIp.TryGetValue(ip!, out var e)) return TimeSpan.Zero;
            if (DateTime.UtcNow - e.FirstFailureUtc > _window) return TimeSpan.Zero;
            if (e.Failures <= _ipSoftAfter) return TimeSpan.Zero;
            var ms = Math.Min(_ipMaxDelayMs, (e.Failures - _ipSoftAfter) * _ipStepMs);
            return TimeSpan.FromMilliseconds(ms);
        }
    }

    /// <summary>تسجيل محاولة فاشلة.</summary>
    public void RecordFailure(string username, string? ip)
    {
        lock (_gate)
        {
            Bump(_byUser, username, _userMaxFailures, _userLock);
            if (!string.IsNullOrEmpty(ip)) Bump(_byIp, ip!, int.MaxValue, TimeSpan.Zero);
        }
    }

    /// <summary>دخول ناجح: بيتصفّر عدّاد الاسم، وعدّاد الـIP بيتصفّر لو مش في نافذة فشل.</summary>
    public void RecordSuccess(string username, string? ip)
    {
        lock (_gate)
        {
            _byUser.Remove(username);
            if (!string.IsNullOrEmpty(ip) && _byIp.TryGetValue(ip!, out var e) && DateTime.UtcNow - e.FirstFailureUtc > _window)
                _byIp.Remove(ip!);
        }
    }

    private void Bump(Dictionary<string, Entry> map, string key, int max, TimeSpan lockFor)
    {
        var now = DateTime.UtcNow;
        if (!map.TryGetValue(key, out var entry) || now - entry.FirstFailureUtc > _window)
        {
            entry = new Entry { FirstFailureUtc = now };
            map[key] = entry;
        }

        entry.Failures++;
        if (max != int.MaxValue && entry.Failures >= max)
        {
            entry.LockedUntilUtc = now + lockFor;
            entry.Failures = 0;
            entry.FirstFailureUtc = now;
        }
    }
}
