using Oust.Api.DataStructures;

namespace Oust.Api.Services;

/// <summary>
/// سجل تعديلات الدرجات — مكدس لكل (تسجيل، مكوّن). قبل أي تعديل بنحفظ القيمة القديمة،
/// والـUndo بيرجّع آخر قيمة. ده تطبيق مباشر للـStack اللي في Lab 3.
///
/// التعقيد: Record O(1) · TryUndo O(1) · Depth O(1) · المساحة O(number of edits) بحد أقصى 20 لكل مكوّن
/// </summary>
public class GradeUndoService
{
    public const int MaxDepthPerComponent = 20;

    public sealed record GradeEdit(
        int EnrollmentId,
        int ComponentId,
        decimal? PreviousScore,
        int EditedByUserId,
        DateTime EditedAt);

    private readonly Dictionary<string, LinkedStack<GradeEdit>> _stacks = new();
    private readonly object _gate = new();

    private static string Key(int enrollmentId, int componentId) => enrollmentId + ":" + componentId;

    /// <summary>تسجيل التعديل قبل تنفيذه — O(1).</summary>
    public void Record(GradeEdit edit)
    {
        lock (_gate)
        {
            var key = Key(edit.EnrollmentId, edit.ComponentId);
            if (!_stacks.TryGetValue(key, out var stack))
            {
                stack = new LinkedStack<GradeEdit>();
                _stacks[key] = stack;
            }

            if (stack.Count >= MaxDepthPerComponent)
            {
                var keep = new List<GradeEdit>();
                while (stack.TryPop(out var older)) keep.Add(older);
                for (var i = Math.Min(keep.Count, MaxDepthPerComponent - 1) - 1; i >= 0; i--) stack.Push(keep[i]);
            }

            stack.Push(edit);
        }
    }

    /// <summary>سحب آخر تعديل — O(1).</summary>
    public bool TryUndo(int enrollmentId, int componentId, out GradeEdit edit)
    {
        lock (_gate)
        {
            if (_stacks.TryGetValue(Key(enrollmentId, componentId), out var stack) && stack.TryPop(out edit))
            {
                return true;
            }
        }
        edit = null;
        return false;
    }

    /// <summary>عدد التعديلات القابلة للرجوع — O(1).</summary>
    public int Depth(int enrollmentId, int componentId)
    {
        lock (_gate)
        {
            return _stacks.TryGetValue(Key(enrollmentId, componentId), out var stack) ? stack.Count : 0;
        }
    }
}
