namespace Oust.Api.DataStructures;

/// <summary>
/// قائمة مترابطة أحادية (Singly Linked List) — كل عقدة فيها القيمة ومؤشر للعقدة اللي بعدها.
/// مستخدمة في: ChatHistoryCache (آخر 50 رسالة لكل روم) وفي الـHashTable (chaining).
///
/// التعقيد:
///   Count           O(1)   — عداد محفوظ
///   AddFirst        O(1)   — تعديل مؤشر واحد
///   AddLast         O(1)   — بفضل مؤشر tail (من غيره كان O(n))
///   Find            O(n)   — أسوأ/متوسط، O(1) لو العنصر أول واحد (best)
///   Remove          O(n)   — لازم نلاقي العقدة الأول
///   Traverse        O(n)   — مرور واحد
///   المساحة         O(n)   — عقدة لكل عنصر (القيمة + مؤشر)
/// </summary>
public class SinglyLinkedList<T>
{
    private sealed class Node
    {
        public T Value;
        public Node Next;
        public Node(T value) => Value = value;
    }

    private Node _head;
    private Node _tail;
    private int _count;

    public int Count => _count;
    public bool IsEmpty => _count == 0;

    /// <summary>إضافة في الأول — O(1).</summary>
    public void AddFirst(T value)
    {
        var node = new Node(value) { Next = _head };
        _head = node;
        if (_tail == null) _tail = node;
        _count++;
    }

    /// <summary>إضافة في الآخر — O(1) مع مؤشر tail.</summary>
    public void AddLast(T value)
    {
        var node = new Node(value);
        if (_tail == null)
        {
            _head = _tail = node;
        }
        else
        {
            _tail.Next = node;
            _tail = node;
        }
        _count++;
    }

    /// <summary>أول عنصر يطابق الشرط، أو default — O(n).</summary>
    public T Find(Func<T, bool> match)
    {
        for (var current = _head; current != null; current = current.Next)
        {
            if (match(current.Value)) return current.Value;
        }
        return default;
    }

    /// <summary>حذف أول عنصر يساوي القيمة — O(n) للبحث + O(1) للحذف.</summary>
    public bool Remove(T value)
    {
        Node previous = null;
        for (var current = _head; current != null; previous = current, current = current.Next)
        {
            if (!EqualityComparer<T>.Default.Equals(current.Value, value)) continue;

            if (previous == null) _head = current.Next;
            else previous.Next = current.Next;

            if (ReferenceEquals(current, _tail)) _tail = previous;
            _count--;
            return true;
        }
        return false;
    }

    /// <summary>حذف أول عنصر — O(1).</summary>
    public bool RemoveFirst(out T value)
    {
        if (_head == null) { value = default; return false; }
        value = _head.Value;
        _head = _head.Next;
        if (_head == null) _tail = null;
        _count--;
        return true;
    }

    /// <summary>مرور على كل العناصر من الأول للآخر — O(n).</summary>
    public IEnumerable<T> Traverse()
    {
        for (var current = _head; current != null; current = current.Next)
        {
            yield return current.Value;
        }
    }

    /// <summary>نسخة في مصفوفة (للترتيب/العرض) — O(n).</summary>
    public T[] ToArray()
    {
        var array = new T[_count];
        var index = 0;
        for (var current = _head; current != null; current = current.Next)
        {
            array[index++] = current.Value;
        }
        return array;
    }

    public void Clear()
    {
        _head = _tail = null;
        _count = 0;
    }
}
