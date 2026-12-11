namespace Oust.Api.DataStructures;

/// <summary>
/// شجرة بحث ثنائية (BST) بمفتاح قابل للمقارنة وقيمة.
/// مستخدمة في: كتالوج المقررات مرتّب بكود المقرر — الـInOrder بيطلعهم مرتّبين بدون أي Sort إضافي.
///
/// التعقيد (h = ارتفاع الشجرة):
///   Insert / TryGet   متوسط O(log n) | أسوأ O(n) لو دخلت مرتّبة فبقت قائمة
///   InOrder           O(n) — مرور على كل العقد، والنتيجة مرتّبة
///   Min / Max         O(h)
///   Height            O(n)
///   المساحة           O(n)
/// </summary>
public class BinarySearchTree<TKey, TValue> where TKey : IComparable<TKey>
{
    private sealed class Node
    {
        public TKey Key;
        public TValue Value;
        public Node Left;
        public Node Right;
        public Node(TKey key, TValue value) { Key = key; Value = value; }
    }

    private Node _root;

    public int Count { get; private set; }

    /// <summary>متوسط O(log n)، أسوأ O(n).</summary>
    public void Insert(TKey key, TValue value)
    {
        if (_root == null)
        {
            _root = new Node(key, value);
            Count = 1;
            return;
        }

        var current = _root;
        while (true)
        {
            var comparison = key.CompareTo(current.Key);
            if (comparison == 0)
            {
                current.Value = value; // تحديث القيمة لنفس المفتاح
                return;
            }
            if (comparison < 0)
            {
                if (current.Left == null) { current.Left = new Node(key, value); Count++; return; }
                current = current.Left;
            }
            else
            {
                if (current.Right == null) { current.Right = new Node(key, value); Count++; return; }
                current = current.Right;
            }
        }
    }

    /// <summary>متوسط O(log n)، أسوأ O(n).</summary>
    public bool TryGet(TKey key, out TValue value)
    {
        var current = _root;
        while (current != null)
        {
            var comparison = key.CompareTo(current.Key);
            if (comparison == 0) { value = current.Value; return true; }
            current = comparison < 0 ? current.Left : current.Right;
        }
        value = default;
        return false;
    }

    /// <summary>المرور في الترتيب: يسار ← الجذر ← يمين = مرتّب تصاعديًا. O(n).</summary>
    public IEnumerable<KeyValuePair<TKey, TValue>> InOrder()
    {
        var stack = new Stack<Node>();
        var current = _root;
        while (current != null || stack.Count > 0)
        {
            while (current != null) { stack.Push(current); current = current.Left; }
            current = stack.Pop();
            yield return new KeyValuePair<TKey, TValue>(current.Key, current.Value);
            current = current.Right;
        }
    }

    /// <summary>O(h).</summary>
    public bool TryMin(out TKey key)
    {
        if (_root == null) { key = default; return false; }
        var current = _root;
        while (current.Left != null) current = current.Left;
        key = current.Key;
        return true;
    }

    /// <summary>O(h).</summary>
    public bool TryMax(out TKey key)
    {
        if (_root == null) { key = default; return false; }
        var current = _root;
        while (current.Right != null) current = current.Right;
        key = current.Key;
        return true;
    }

    /// <summary>O(n).</summary>
    public int Height() => HeightOf(_root);

    private static int HeightOf(Node node) =>
        node == null ? 0 : 1 + Math.Max(HeightOf(node.Left), HeightOf(node.Right));
}
