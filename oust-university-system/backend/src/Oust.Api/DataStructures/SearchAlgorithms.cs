namespace Oust.Api.DataStructures;

/// <summary>
/// خوارزميات البحث المكتوبة بأيدينا — بتشتغل على الـ7200 حساب في النظام.
/// مستخدمة في: «البحث السريع» في لوحة الإدارة (بحث ثنائي على الأكواد المرتّبة)
/// وفي صفحة القياس للمقارنة بين الخطي والثنائي وجدول التجزئة.
///
/// التعقيد:
///   LinearSearch   Best O(1) | Average O(n) | Worst O(n) | مساحة O(1)
///   BinarySearch   Best O(1) | Average O(log n) | Worst O(log n) | مساحة O(1) — بشرط المصفوفة مرتّبة
/// </summary>
public static class SearchAlgorithms
{
    /// <summary>بحث خطي — O(n) في المتوسط والأسوأ، O(1) في الأفضل.</summary>
    public static int LinearSearch<T>(IReadOnlyList<T> items, Func<T, bool> match, out int comparisons)
    {
        comparisons = 0;
        for (var i = 0; i < items.Count; i++)
        {
            comparisons++;
            if (match(items[i])) return i;
        }
        return -1;
    }

    /// <summary>بحث ثنائي على مصفوفة مرتّبة من النصوص — O(log n). بيرجع -1 لو مش موجود.</summary>
    public static int BinarySearch(IReadOnlyList<string> sortedItems, string target, out int comparisons)
    {
        comparisons = 0;
        var low = 0;
        var high = sortedItems.Count - 1;

        while (low <= high)
        {
            var middle = low + (high - low) / 2;
            comparisons++;
            var comparison = string.CompareOrdinal(sortedItems[middle], target);

            if (comparison == 0) return middle;
            if (comparison < 0) low = middle + 1;
            else high = middle - 1;
        }

        return -1;
    }

    /// <summary>بحث ثنائي عام بمفتاح مستخرج من العنصر — O(log n).</summary>
    public static int BinarySearchBy<T, TKey>(IReadOnlyList<T> sortedItems, TKey target, Func<T, TKey> keySelector, out int comparisons)
        where TKey : IComparable<TKey>
    {
        comparisons = 0;
        var low = 0;
        var high = sortedItems.Count - 1;

        while (low <= high)
        {
            var middle = low + (high - low) / 2;
            comparisons++;
            var comparison = keySelector(sortedItems[middle]).CompareTo(target);

            if (comparison == 0) return middle;
            if (comparison < 0) low = middle + 1;
            else high = middle - 1;
        }

        return -1;
    }
}
