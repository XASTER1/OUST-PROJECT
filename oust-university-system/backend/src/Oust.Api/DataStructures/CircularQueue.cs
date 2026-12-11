namespace Oust.Api.DataStructures;

/// <summary>
/// طابور دائري (Circular Queue) بسعة ثابتة — بيلف على المصفوفة بمؤشرين (head/count) فمفيش إزاحة عناصر.
/// مستخدم في: AdvisorRequestQueue (طلبات المستشار تتنفذ بالترتيب) وSectionWaitingList.
///
/// التعقيد:
///   Enqueue / Dequeue / Front   O(1)
///   IsFull / IsEmpty / Count    O(1)
///   المساحة                     O(capacity) — ثابتة مهما كان عدد العمليات
/// </summary>
public class CircularQueue<T>
{
    private readonly T[] _buffer;
    private int _head;
    private int _count;

    public CircularQueue(int capacity)
    {
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        _buffer = new T[capacity];
    }

    public int Capacity => _buffer.Length;
    public int Count => _count;
    public bool IsEmpty => _count == 0;
    public bool IsFull => _count == _buffer.Length;

    /// <summary>O(1) — بيرجع false لو الطابور مليان (مش بيرمي استثناء).</summary>
    public bool Enqueue(T value)
    {
        if (IsFull) return false;
        var tail = (_head + _count) % _buffer.Length;
        _buffer[tail] = value;
        _count++;
        return true;
    }

    /// <summary>O(1).</summary>
    public bool TryDequeue(out T value)
    {
        if (IsEmpty) { value = default; return false; }
        value = _buffer[_head];
        _buffer[_head] = default;
        _head = (_head + 1) % _buffer.Length;
        _count--;
        return true;
    }

    /// <summary>O(1).</summary>
    public T Dequeue()
    {
        if (!TryDequeue(out var value)) throw new InvalidOperationException("الطابور فاضي.");
        return value;
    }

    /// <summary>O(1).</summary>
    public T Front()
    {
        if (IsEmpty) throw new InvalidOperationException("الطابور فاضي.");
        return _buffer[_head];
    }

    public bool TryFront(out T value)
    {
        if (IsEmpty) { value = default; return false; }
        value = _buffer[_head];
        return true;
    }

    public IEnumerable<T> Snapshot()
    {
        for (var i = 0; i < _count; i++)
        {
            yield return _buffer[(_head + i) % _buffer.Length];
        }
    }
}
