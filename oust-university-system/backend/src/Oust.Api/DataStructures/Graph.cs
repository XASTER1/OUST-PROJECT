namespace Oust.Api.DataStructures;

/// <summary>
/// رسم بياني موجّه بقائمة تجاور (Adjacency List).
/// مستخدم في: رسم المتطلبات السابقة بين المقررات — BFS لأقصر سلسلة متطلبات،
/// DFS وTopologicalSort لترتيب دراسة مقترح، وكشف الدواير في المتطلبات.
///
/// التعقيد:
///   AddVertex / AddEdge   O(1)
///   BFS / DFS             O(V + E)
///   TopologicalSort       O(V + E)
///   HasCycle              O(V + E)
///   ShortestPath (BFS)    O(V + E)
///   المساحة               O(V + E)
/// </summary>
public class Graph
{
    private readonly Dictionary<int, List<int>> _adjacency = new();

    public int VertexCount => _adjacency.Count;
    public int EdgeCount => _adjacency.Values.Sum(list => list.Count);
    public IEnumerable<int> Vertices => _adjacency.Keys;

    /// <summary>O(1).</summary>
    public void AddVertex(int vertex)
    {
        if (!_adjacency.ContainsKey(vertex)) _adjacency[vertex] = new List<int>();
    }

    /// <summary>O(1) — إضافة حافة من u إلى v (موجّهة).</summary>
    public void AddEdge(int from, int to)
    {
        AddVertex(from);
        AddVertex(to);
        if (!_adjacency[from].Contains(to)) _adjacency[from].Add(to);
    }

    /// <summary>اتساع أولًا — O(V + E). بيطلع العقد بترتيب المسافة من نقطة البداية.</summary>
    public IEnumerable<int> BFS(int start)
    {
        if (!_adjacency.ContainsKey(start)) yield break;

        var visited = new HashSet<int> { start };
        var queue = new Queue<int>();
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            var vertex = queue.Dequeue();
            yield return vertex;

            foreach (var neighbour in _adjacency[vertex])
            {
                if (visited.Add(neighbour)) queue.Enqueue(neighbour);
            }
        }
    }

    /// <summary>عمق أولًا (بمكدس صريح) — O(V + E).</summary>
    public IEnumerable<int> DFS(int start)
    {
        if (!_adjacency.ContainsKey(start)) yield break;

        var visited = new HashSet<int>();
        var stack = new Stack<int>();
        stack.Push(start);

        while (stack.Count > 0)
        {
            var vertex = stack.Pop();
            if (!visited.Add(vertex)) continue;
            yield return vertex;

            var neighbours = _adjacency[vertex];
            for (var i = neighbours.Count - 1; i >= 0; i--)
            {
                if (!visited.Contains(neighbours[i])) stack.Push(neighbours[i]);
            }
        }
    }

    /// <summary>ترتيب طوبولوجي (خوارزمية Kahn) — O(V + E). بيرجع null لو فيه دورة.</summary>
    public List<int> TopologicalSort()
    {
        var inDegree = _adjacency.Keys.ToDictionary(vertex => vertex, _ => 0);
        foreach (var edges in _adjacency.Values)
        {
            foreach (var to in edges)
            {
                if (inDegree.ContainsKey(to)) inDegree[to]++;
            }
        }

        var queue = new Queue<int>(inDegree.Where(pair => pair.Value == 0).Select(pair => pair.Key));
        var order = new List<int>(_adjacency.Count);

        while (queue.Count > 0)
        {
            var vertex = queue.Dequeue();
            order.Add(vertex);

            foreach (var neighbour in _adjacency[vertex])
            {
                inDegree[neighbour]--;
                if (inDegree[neighbour] == 0) queue.Enqueue(neighbour);
            }
        }

        return order.Count == _adjacency.Count ? order : null; // null = فيه دورة
    }

    /// <summary>كشف الدواير — O(V + E) عن طريق الترتيب الطوبولوجي.</summary>
    public bool HasCycle() => TopologicalSort() == null;

    /// <summary>أقصر مسار (أقل عدد خطوات) من start لـ target بـBFS — O(V + E).</summary>
    public List<int> ShortestPath(int start, int target)
    {
        if (!_adjacency.ContainsKey(start) || !_adjacency.ContainsKey(target)) return new List<int>();
        if (start == target) return new List<int> { start };

        var previous = new Dictionary<int, int>();
        var visited = new HashSet<int> { start };
        var queue = new Queue<int>();
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            var vertex = queue.Dequeue();
            foreach (var neighbour in _adjacency[vertex])
            {
                if (!visited.Add(neighbour)) continue;
                previous[neighbour] = vertex;
                if (neighbour == target)
                {
                    var path = new List<int> { target };
                    var step = target;
                    while (previous.ContainsKey(step))
                    {
                        step = previous[step];
                        path.Insert(0, step);
                    }
                    return path;
                }
                queue.Enqueue(neighbour);
            }
        }

        return new List<int>();
    }
}
