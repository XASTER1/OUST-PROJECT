using System.Collections.Concurrent;

namespace Oust.Api.Services;

/// <summary>
/// مؤشرات أداء (KPIs) بسيطة بدون مكتبات: عدد الطلبات، زمن الاستجابة التراكمي، معدل الأخطاء،
/// وتوزيع الطلبات على المسارات. بيتقرأ من /metrics.
/// </summary>
public class MetricsService
{
    private long _requests;
    private long _errors;
    private long _totalMilliseconds;
    private readonly ConcurrentDictionary<string, (long Count, long Milliseconds, long Errors)> _byPath = new();
    private readonly DateTime _startedAt = DateTime.UtcNow;

    public void Record(string path, double milliseconds, int statusCode)
    {
        Interlocked.Increment(ref _requests);
        Interlocked.Add(ref _totalMilliseconds, (long)milliseconds);
        if (statusCode >= 400) Interlocked.Increment(ref _errors);

        _byPath.AddOrUpdate(
            path,
            _ => (1L, (long)milliseconds, statusCode >= 400 ? 1L : 0L),
            (_, current) => (current.Count + 1, current.Milliseconds + (long)milliseconds, current.Errors + (statusCode >= 400 ? 1 : 0)));
    }

    public object Snapshot()
    {
        var requests = Interlocked.Read(ref _requests);
        var errors = Interlocked.Read(ref _errors);
        var totalMs = Interlocked.Read(ref _totalMilliseconds);

        return new
        {
            startedAt = _startedAt,
            uptimeSeconds = Math.Round((DateTime.UtcNow - _startedAt).TotalSeconds, 1),
            requests,
            errors,
            errorRatePercent = requests == 0 ? 0 : Math.Round(errors * 100.0 / requests, 2),
            averageResponseMs = requests == 0 ? 0 : Math.Round((double)totalMs / requests, 2),
            requestsPerMinute = Math.Round(requests / Math.Max(1, (DateTime.UtcNow - _startedAt).TotalMinutes), 1),
            topPaths = _byPath
                .OrderByDescending(pair => pair.Value.Count)
                .Take(10)
                .Select(pair => new
                {
                    path = pair.Key,
                    count = pair.Value.Count,
                    averageMs = Math.Round((double)pair.Value.Milliseconds / Math.Max(1, pair.Value.Count), 2),
                    errors = pair.Value.Errors
                })
        };
    }
}
