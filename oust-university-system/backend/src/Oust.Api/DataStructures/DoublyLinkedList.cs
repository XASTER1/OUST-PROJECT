namespace Oust.Api.DataStructures;

/// <summary>
/// قائمة مترابطة مزدوجة (Doubly Linked List) — كل عقدة فيها مؤشر للسابق واللي بعده.
/// مستخدمة في: سجل نشاط الطالب — بنمشي فيه في الاتجاهين (الأحدث/الأقدم).
///
/// التعقيد:
///   AddFirst / AddLast      O(1)
///   RemoveFirst/RemoveLast  O(1)
///   Find / Remove(value)    O(n)
///   Traverse / Backward     O(n)
///   المساحة                 O(n) — عقدة فيها مؤشرين
/// </summary>
public class DoublyLinkedList<T>
{
    private sealed class Node
    {
        public T Value;
        public Node Previous;
        public Node Next;
        public Node(T value) => Value = value;
    }

    private Node _head;
    private Node _tail;
    private int _count;

    public int Count => _count;
    public bool IsEmpty => _count == 0;

    /// <summary>O(1).</summary>
    public void AddFirst(T value)
    {
        var node = new Node(value) { Next = _head };
        if (_head != null) _head.Previous = node;
        _head = node;
        if (_tail == null) _tail = node;
        _count++;
    }

    /// <summary>O(1).</summary>
    public void AddLast(T value)
    {
        var node = new Node(value) { Previous = _tail };
        if (_tail != null) _tail.Next = node;
        _tail = node;
        if (_head == null) _head = node;
        _count++;
    }

    /// <summary>O(1).</summary>
    public bool RemoveFirst(out T value)
    {
        if (_head == null) { value = default; return false; }
        value = _head.Value;
        _head = _head.Next;
        if (_head == null) _tail = null;
        else _head.Previous = null;
        _count--;
        return true;
    }

    /// <summary>O(1).</summary>
    public bool RemoveLast(out T value)
    {
        if (_tail == null) { value = default; return false; }
        value = _tail.Value;
        _tail = _tail.Previous;
        if (_tail == null) _head = null;
        else _tail.Next = null;
        _count--;
        return true;
    }

    /// <summary>O(n).</summary>
    public bool Remove(T value)
    {
        for (var current = _head; current != null; current = current.Next)
        {
            if (!EqualityComparer<T>.Default.Equals(current.Value, value)) continue;

            if (current.Previous != null) current.Previous.Next = current.Next;
            else _head = current.Next;

            if (current.Next != null) current.Next.Previous = current.Previous;
            else _tail = current.Previous;

            _count--;
            return true;
        }
        return false;
    }

    /// <summary>O(n).</summary>
    public T Find(Func<T, bool> match)
    {
        for (var current = _head; current != null; current = current.Next)
        {
            if (match(current.Value)) return current.Value;
        }
        return default;
    }

    /// <summary>من الأحدث للأقدم — O(n).</summary>
    public IEnumerable<T> TraverseBackward()
    {
        for (var current = _tail; current != null; current = current.Previous)
        {
            yield return current.Value;
        }
    }

    /// <summary>O(n).</summary>
    public IEnumerable<T> Traverse()
    {
        for (var current = _head; current != null; current = current.Next)
        {
            yield return current.Value;
        }
    }
}
