namespace Oust.Api.DataStructures;

/// <summary>
/// مكدس مترابط (LIFO) — مبني على عقد مترابطة مش مصفوفة، فمفيش سقف حجم ولا إعادة تخصيص.
/// مستخدم في: GradeUndoService — كل تعديل درجة بيتحفظ كنسخة قبل التعديل، والـUndo بيرجّع آخر نسخة.
///
/// التعقيد (كل العمليات O(1)):
///   Push   O(1) — إضافة عقدة في الأول
///   Pop    O(1)
///   Peek   O(1)
///   IsEmpty/Count O(1)
///   المساحة O(n)
/// </summary>
public class LinkedStack<T>
{
    private sealed class Node
    {
        public T Value;
        public Node Next;
        public Node(T value) => Value = value;
    }

    private Node _top;
    private int _count;

    public int Count => _count;
    public bool IsEmpty => _top == null;

    /// <summary>O(1).</summary>
    public void Push(T value)
    {
        _top = new Node(value) { Next = _top };
        _count++;
    }

    /// <summary>O(1).</summary>
    public T Pop()
    {
        if (_top == null) throw new InvalidOperationException("المكدس فاضي.");
        var value = _top.Value;
        _top = _top.Next;
        _count--;
        return value;
    }

    /// <summary>O(1).</summary>
    public bool TryPop(out T value)
    {
        if (_top == null) { value = default; return false; }
        value = _top.Value;
        _top = _top.Next;
        _count--;
        return true;
    }

    /// <summary>O(1).</summary>
    public T Peek()
    {
        if (_top == null) throw new InvalidOperationException("المكدس فاضي.");
        return _top.Value;
    }

    public void Clear()
    {
        _top = null;
        _count = 0;
    }
}
