using Oust.Api.Data.Excel;
using Oust.Api.Models;

namespace Oust.Api.Services;

/// <summary>
/// توزيع سكاشن المقررات على المعيدين بتدفق شاملة (min-cost max-flow) على أسبوع كامل:
/// - كل سكشن بيتسند لمعيد واحد، والمعيد بياخد مقررات تخصصه بس.
/// - كل (مقرر، معيد، يوم) بيتحدد بسقف (cap) — 1 معناها سكشن واحد في اليوم، 2 معناها اتنين كتير.
/// - حمل المعيد متوازن (سقف 16 سكشن، وتكلفة متزايدة عشان التوزيع يبقى متساوي).
/// الدالة read-only: بترجّع خطة ومقاييس، ومش بتلمس البيانات غير لو apply = true.
/// </summary>
public static class StaffFlow
{
    private const int MaxLoadPerTa = 16;

    private sealed class Edge
    {
        public int To, Cap, Cost, Rev;
        public Edge(int to, int cap, int cost, int rev) { To = to; Cap = cap; Cost = cost; Rev = rev; }
    }

    private static void Add(List<Edge>[] g, int u, int v, int cap, int cost)
    {
        g[u].Add(new Edge(v, cap, cost, g[v].Count));
        g[v].Add(new Edge(u, 0, -cost, g[u].Count - 1));
    }

    private static (int Flow, int Cost) MinCostFlow(List<Edge>[] g, int src, int snk)
    {
        var n = g.Length;
        var flow = 0;
        var cost = 0;
        while (true)
        {
            var dist = new int[n];
            var inQueue = new bool[n];
            var pv = new int[n];
            var pe = new int[n];
            for (var i = 0; i < n; i++) { dist[i] = int.MaxValue; pv[i] = -1; pe[i] = -1; }
            dist[src] = 0;
            var queue = new Queue<int>();
            queue.Enqueue(src);
            inQueue[src] = true;
            while (queue.Count > 0)
            {
                var u = queue.Dequeue();
                inQueue[u] = false;
                for (var i = 0; i < g[u].Count; i++)
                {
                    var e = g[u][i];
                    if (e.Cap <= 0 || dist[u] == int.MaxValue) continue;
                    if (dist[e.To] <= dist[u] + e.Cost) continue;
                    dist[e.To] = dist[u] + e.Cost;
                    pv[e.To] = u;
                    pe[e.To] = i;
                    if (!inQueue[e.To]) { inQueue[e.To] = true; queue.Enqueue(e.To); }
                }
            }
            if (dist[snk] == int.MaxValue) break;
            var push = int.MaxValue;
            for (var v = snk; v != src; v = pv[v]) push = Math.Min(push, g[pv[v]][pe[v]].Cap);
            for (var v = snk; v != src; v = pv[v])
            {
                var e = g[pv[v]][pe[v]];
                e.Cap -= push;
                g[v][e.Rev].Cap += push;
            }
            flow += push;
            cost += push * dist[snk];
        }
        return (flow, cost);
    }

    private static string SpecOfCourse(string? code)
    {
        var c = (code ?? string.Empty).ToUpperInvariant();
        var i = 0;
        while (i < c.Length && char.IsLetter(c[i])) i++;
        return c.Substring(0, i);
    }

    public static object Plan(ExcelDataContext db, int targetTas, int perDayCap)
    {
        perDayCap = Math.Clamp(perDayCap, 1, 3);
        var courses = db.Courses.Items.ToDictionary(c => c.Id);
        var sections = db.Sections.Items.OrderBy(s => s.Id).ToList();
        var specOf = courses.ToDictionary(kv => kv.Key, kv => SpecOfCourse(kv.Value.Code));

        var specSections = sections.GroupBy(s => specOf[s.CourseId]).ToDictionary(g => g.Key, g => g.Count());
        var cdCount = sections.GroupBy(s => (s.CourseId, s.Day)).ToDictionary(g => g.Key, g => g.Count());
        var peak = sections.GroupBy(s => (specOf[s.CourseId], s.CourseId, s.Day))
                            .GroupBy(g => g.Key.Item1)
                            .ToDictionary(g => g.Key, g => g.Max(x => x.Count()));

        // عدد المعيدين المطلوب لكل تخصص: الأكبر بين (ذروة اليوم / السقف) و(السكاشن / أقصى حمل)
        var alloc = specSections.ToDictionary(kv => kv.Key,
            kv => Math.Max((int)Math.Ceiling(peak[kv.Key] / (double)perDayCap),
                           (int)Math.Ceiling(kv.Value / (double)MaxLoadPerTa)));
        while (alloc.Values.Sum() < targetTas)
        {
            var best = alloc.Keys.OrderByDescending(k => specSections[k] / (double)alloc[k]).First();
            alloc[best]++;
        }
        while (alloc.Values.Sum() > targetTas)
        {
            var best = alloc.Keys.Where(k => alloc[k] > 1).OrderByDescending(k => alloc[k]).FirstOrDefault();
            if (best == null) break;
            alloc[best]--;
        }

        var cdPairs = cdCount.Keys.OrderBy(k => k.CourseId).ThenBy(k => k.Day).ToList();
        var cdIndex = cdPairs.Select((k, i) => (k, i)).ToDictionary(x => x.k, x => x.i);
        var taList = alloc.OrderBy(kv => kv.Key).SelectMany(kv => Enumerable.Range(1, kv.Value).Select(i => (Spec: kv.Key, Num: i))).ToList();
        var taIndex = taList.Select((t, i) => (t, i)).ToDictionary(x => x.t, x => x.i);

        var cdBase = 1;
        var taBase = cdBase + cdPairs.Count;
        var n = taBase + taList.Count + 1;
        var src = 0;
        var snk = n - 1;
        var graph = new List<Edge>[n];
        for (var i = 0; i < n; i++) graph[i] = new List<Edge>();

        foreach (var pair in cdPairs) Add(graph, src, cdBase + cdIndex[pair], cdCount[pair], 0);
        foreach (var pair in cdPairs)
        {
            var spec = specOf[pair.CourseId];
            for (var j = 0; j < taList.Count; j++)
                if (taList[j].Spec == spec)
                    Add(graph, cdBase + cdIndex[pair], taBase + j, perDayCap, 0);
        }
        for (var j = 0; j < taList.Count; j++)
            for (var k = 1; k <= MaxLoadPerTa; k++)
                Add(graph, taBase + j, snk, 1, 2 * k - 1);

        var (flow, cost) = MinCostFlow(graph, src, snk);

        // استخراج الخطة: كل (مقرر، يوم) بيتوزّع على المعيدين حسب التدفق
        var plan = new Dictionary<int, (string Spec, int Num)>();
        var load = new Dictionary<(string, int), int>();
        foreach (var pair in cdPairs)
        {
            var take = new List<(string Spec, int Num)>();
            var node = cdBase + cdIndex[pair];
            foreach (var e in graph[node])
            {
                if (e.To < taBase || e.To >= taBase + taList.Count) continue;
                var used = perDayCap - e.Cap;
                for (var i = 0; i < used; i++) take.Add(taList[e.To - taBase]);
            }
            var pool = sections.Where(s => s.CourseId == pair.CourseId && s.Day == pair.Day).OrderBy(s => s.Id).ToList();
            for (var i = 0; i < take.Count && i < pool.Count; i++)
            {
                plan[pool[i].Id] = take[i];
                var key = take[i];
                load[key] = load.TryGetValue(key, out var v) ? v + 1 : 1;
            }
        }

        var pairs = plan.GroupBy(kv => (kv.Value.Spec, kv.Value.Num))
                        .Select(g => new
                        {
                            ta = g.Key.Spec + "-" + g.Key.Num,
                            sections = g.Count(),
                            distinctDays = g.Select(x => sections.First(s => s.Id == x.Key).Day).Distinct().Count()
                        }).ToList();

        return new
        {
            perDayCap,
            targetTas,
            allocatedTas = taList.Count,
            allocPerSpec = alloc.OrderBy(kv => kv.Key).ToDictionary(kv => kv.Key, kv => kv.Value),
            sectionsTotal = sections.Count,
            sectionsAssigned = plan.Count,
            sectionsUnassigned = sections.Count - plan.Count,
            flow,
            cost,
            loadMin = load.Count == 0 ? 0 : load.Values.Min(),
            loadMax = load.Count == 0 ? 0 : load.Values.Max(),
            tasUsed = load.Count,
            courseTaPairs = pairs.Count,
            pairsOnFiveDays = pairs.Count(p => p.distinctDays == 5)
        };
    }
}
