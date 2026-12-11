namespace Oust.Api.DataStructures;

/// <summary>إحصائيات الترتيب: عدد المقارنات، عدد التبديلات، والزمن بالمللي ثانية.</summary>
public class SortStats
{
    public long Comparisons { get; set; }
    public long Swaps { get; set; }
    public double ElapsedMilliseconds { get; set; }
    public string Algorithm { get; set; } = string.Empty;
    public int ItemCount { get; set; }
}

/// <summary>
/// خوارزميات الترتيب المكتوبة بأيدينا — بتستخدم في ترتيب الطلاب بالمعدل التراكمي
/// في صفحة الإدارة، وفي صفحة القياس للمقارنة بين الفقاعي والدمج والسريع.
///
/// التعقيد:
///   BubbleSort   Best O(n) (بالمعلّم) | Average O(n²) | Worst O(n²) | مساحة O(1)
///   MergeSort    Best/Average/Worst O(n log n) | مساحة O(n) — الفضاء المساعد
///   QuickSort    Best/Average O(n log n) | Worst O(n²) لو المحور دايمًا أصغر/أكبر عنصر | مساحة O(log n) للمكدس
/// </summary>
public static class SortAlgorithms
{
    /// <summary>ترتيب فقاعي — O(n²) في المتوسط والأسوأ، O(n) في الأفضل لو المصفوفة مرتّبة (مع العلم).</summary>
    public static SortStats BubbleSort<T>(T[] items, Comparison<T> compare)
    {
        var stats = new SortStats { Algorithm = "BubbleSort", ItemCount = items.Length };
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var swapped = true;

        for (var i = 0; i < items.Length - 1 && swapped; i++)
        {
            swapped = false;
            for (var j = 0; j < items.Length - 1 - i; j++)
            {
                stats.Comparisons++;
                if (compare(items[j], items[j + 1]) <= 0) continue;

                (items[j], items[j + 1]) = (items[j + 1], items[j]);
                stats.Swaps++;
                swapped = true;
            }
        }

        watch.Stop();
        stats.ElapsedMilliseconds = watch.Elapsed.TotalMilliseconds;
        return stats;
    }

    /// <summary>ترتيب بالدمج (فرّق تسد) — O(n log n) في كل الحالات، ومساحة O(n).</summary>
    public static SortStats MergeSort<T>(T[] items, Comparison<T> compare)
    {
        var stats = new SortStats { Algorithm = "MergeSort", ItemCount = items.Length };
        var watch = System.Diagnostics.Stopwatch.StartNew();
        MergeSortRange(items, new T[items.Length], 0, items.Length - 1, compare, stats);
        watch.Stop();
        stats.ElapsedMilliseconds = watch.Elapsed.TotalMilliseconds;
        return stats;
    }

    private static void MergeSortRange<T>(T[] items, T[] buffer, int left, int right, Comparison<T> compare, SortStats stats)
    {
        if (left >= right) return;

        var middle = left + (right - left) / 2;
        MergeSortRange(items, buffer, left, middle, compare, stats);
        MergeSortRange(items, buffer, middle + 1, right, compare, stats);
        Merge(items, buffer, left, middle, right, compare, stats);
    }

    private static void Merge<T>(T[] items, T[] buffer, int left, int middle, int right, Comparison<T> compare, SortStats stats)
    {
        var i = left;
        var j = middle + 1;
        var k = left;

        while (i <= middle && j <= right)
        {
            stats.Comparisons++;
            if (compare(items[i], items[j]) <= 0) buffer[k++] = items[i++];
            else buffer[k++] = items[j++];
        }
        while (i <= middle) buffer[k++] = items[i++];
        while (j <= right) buffer[k++] = items[j++];

        for (var index = left; index <= right; index++)
        {
            items[index] = buffer[index];
            stats.Swaps++;
        }
    }

    /// <summary>ترتيب سريع (فرّق تسد) — متوسط O(n log n)، أسوأ O(n²).</summary>
    public static SortStats QuickSort<T>(T[] items, Comparison<T> compare)
    {
        var stats = new SortStats { Algorithm = "QuickSort", ItemCount = items.Length };
        var watch = System.Diagnostics.Stopwatch.StartNew();
        QuickSortRange(items, 0, items.Length - 1, compare, stats);
        watch.Stop();
        stats.ElapsedMilliseconds = watch.Elapsed.TotalMilliseconds;
        return stats;
    }

    private static void QuickSortRange<T>(T[] items, int low, int high, Comparison<T> compare, SortStats stats)
    {
        while (low < high)
        {
            var pivotIndex = Partition(items, low, high, compare, stats);
            // نرتّب الجزء الأصغر الأول عشان عمق المكدس يفضل O(log n)
            if (pivotIndex - low < high - pivotIndex)
            {
                QuickSortRange(items, low, pivotIndex - 1, compare, stats);
                low = pivotIndex + 1;
            }
            else
            {
                QuickSortRange(items, pivotIndex + 1, high, compare, stats);
                high = pivotIndex - 1;
            }
        }
    }

    private static int Partition<T>(T[] items, int low, int high, Comparison<T> compare, SortStats stats)
    {
        var pivot = items[high];
        var smaller = low - 1;

        for (var i = low; i < high; i++)
        {
            stats.Comparisons++;
            if (compare(items[i], pivot) > 0) continue;

            smaller++;
            (items[smaller], items[i]) = (items[i], items[smaller]);
            stats.Swaps++;
        }

        (items[smaller + 1], items[high]) = (items[high], items[smaller + 1]);
        stats.Swaps++;
        return smaller + 1;
    }
}
