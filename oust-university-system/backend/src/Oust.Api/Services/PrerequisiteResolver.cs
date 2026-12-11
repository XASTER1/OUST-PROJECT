using Oust.Api.DataStructures;

namespace Oust.Api.Services;

/// <summary>
/// حل المتطلبات السابقة بالعودية — دالة CanEnroll بتمشي في سلسلة المتطلبات
/// (مقرر يحتاج مقرر يحتاج مقرر …) لحد ما تلاقي متطلب متسجل أو توصل لـnull.
/// HashSet للزيارة (كشف الدواير) + Dictionary للـmemoization عشان مايتكررش الحساب.
///
/// التعقيد: CanEnroll بدون memo O(depth) لكل استعلام، وبالـmemo O(1) للاستعلامات المتكررة.
///          Build O(n) · HasCycle O(n × depth) · المساحة O(n)
/// </summary>
public class PrerequisiteResolver
{
    private readonly Dictionary<string, string> _prerequisiteOf = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, bool> _memo = new(StringComparer.OrdinalIgnoreCase);

    public PrerequisiteResolver(IEnumerable<(string Code, string PrerequisiteCode)> courses)
    {
        foreach (var (code, prerequisite) in courses)
        {
            _prerequisiteOf[code] = string.IsNullOrWhiteSpace(prerequisite) ? null : prerequisite;
        }
    }

    public int CourseCount => _prerequisiteOf.Count;

    /// <summary>هل الطالب يقدر يسجّل المقرر؟ عودية على سلسلة المتطلبات. O(depth) أول مرة، O(1) بعدها.</summary>
    public bool CanEnroll(string code, HashSet<string> enrolled) =>
        CanEnroll(code, enrolled, new HashSet<string>(StringComparer.OrdinalIgnoreCase));

    private bool CanEnroll(string code, HashSet<string> enrolled, HashSet<string> visiting)
    {
        if (string.IsNullOrWhiteSpace(code)) return true;              // مفيش متطلب سابق
        if (enrolled.Contains(code)) return true;                      // متسجل بالفعل
        if (_memo.TryGetValue(code, out var cached)) return cached;    // نتيجة محفوظة

        if (!visiting.Add(code)) return false;                         // دورة في المتطلبات

        if (!_prerequisiteOf.TryGetValue(code, out var prerequisite))
        {
            visiting.Remove(code);
            _memo[code] = false;
            return false;
        }

        var result = CanEnroll(prerequisite, enrolled, visiting);
        visiting.Remove(code);
        _memo[code] = result;
        return result;
    }

    /// <summary>سلسلة المتطلبات من المقرر لحد أول متطلب مفيش قبله — O(depth).</summary>
    public List<string> ChainOf(string code)
    {
        var chain = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var current = code;

        while (!string.IsNullOrWhiteSpace(current) && seen.Add(current))
        {
            chain.Add(current);
            current = _prerequisiteOf.TryGetValue(current, out var prerequisite) ? prerequisite : null;
        }

        return chain;
    }

    /// <summary>كشف دواير في المتطلبات — O(n × depth) في أسوأ حالة.</summary>
    public bool HasCycle()
    {
        foreach (var code in _prerequisiteOf.Keys)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var current = code;
            while (!string.IsNullOrWhiteSpace(current))
            {
                if (!seen.Add(current)) return true;
                current = _prerequisiteOf.TryGetValue(current, out var prerequisite) ? prerequisite : null;
            }
        }
        return false;
    }

    /// <summary>الرسم البياني للمتطلبات — يستخدمه الترتيب الطوبولوجي في خطة الدراسة. O(n).</summary>
    public Graph ToGraph()
    {
        var graph = new Graph();
        var index = 0;
        var ids = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        int IdOf(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return -1;
            if (ids.TryGetValue(code, out var existing)) return existing;
            var id = index++;
            ids[code] = id;
            graph.AddVertex(id);
            return id;
        }

        foreach (var pair in _prerequisiteOf)
        {
            var courseId = IdOf(pair.Key);
            var prerequisiteId = IdOf(pair.Value);
            if (prerequisiteId >= 0) graph.AddEdge(prerequisiteId, courseId); // المتطلب قبل المقرر
        }

        return graph;
    }
}
