using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oust.Api.Data;
using Oust.Api.DataStructures;
using Oust.Api.Models;

namespace Oust.Api.Controllers;

/// <summary>
/// تجارب القياس (Benchmarks) اللي بتتعرض في صفحة «هياكل البيانات».
/// كل الأرقام بتتحسب فعليًا هنا على بيانات النظام الحقيقية (7200 حساب) — مش أرقام مكتوبة.
/// </summary>
[ApiController]
[Route("api/benchmarks")]
[Authorize]
public class BenchmarksController : ControllerBase
{
    private readonly AppDbContext _db;

    public BenchmarksController(AppDbContext db) => _db = db;

    /// <summary>بحث في 7200 حساب: خطي O(n) ضد ثنائي O(log n) ضد جدول تجزئة O(1) متوسط.</summary>
    [HttpGet("search")]
    public async Task<IActionResult> Search()
    {
        var codes = await _db.Users
            .Where(u => u.Role == UserRole.Student)
            .Select(u => u.Username)
            .ToListAsync();

        if (codes.Count == 0) return BadRequest(new { message = "مفيش حسابات في قاعدة البيانات." });

        codes.Sort(StringComparer.Ordinal);
        var target = codes[^1];                 // أسوأ حالة للبحث الخطي: آخر عنصر
        var missing = "ZZ-9-9999";              // حالة «مش موجود»: البحث الثنائي بيقف عند log n مقارنة

        var linearWatch = System.Diagnostics.Stopwatch.StartNew();
        var linearIndex = SearchAlgorithms.LinearSearch(codes, c => c == target, out var linearComparisons);
        linearWatch.Stop();

        var binaryWatch = System.Diagnostics.Stopwatch.StartNew();
        var binaryIndex = SearchAlgorithms.BinarySearch(codes, target, out var binaryComparisons);
        binaryWatch.Stop();

        var hashBuildWatch = System.Diagnostics.Stopwatch.StartNew();
        var table = new HashTable<string, int>(capacityHint(codes.Count));
        for (var i = 0; i < codes.Count; i++) table.Put(codes[i], i);
        hashBuildWatch.Stop();

        var hashWatch = System.Diagnostics.Stopwatch.StartNew();
        var found = table.TryGet(target, out var hashIndex);
        hashWatch.Stop();

        return Ok(new
        {
            n = codes.Count,
            target,
            results = new object[]
            {
                new { algorithm = "Linear Search", complexity = "O(n)", comparisons = linearComparisons,
                      elapsedMs = Math.Round(linearWatch.Elapsed.TotalMilliseconds, 4), index = linearIndex },
                new { algorithm = "Binary Search", complexity = "O(log n)", comparisons = binaryComparisons,
                      elapsedMs = Math.Round(binaryWatch.Elapsed.TotalMilliseconds, 4), index = binaryIndex },
                new { algorithm = "Hash Table (Get)", complexity = "O(1) متوسط", comparisons = 1,
                      elapsedMs = Math.Round(hashWatch.Elapsed.TotalMilliseconds, 4), index = found ? hashIndex : -1 }
            },
            hashTable = new
            {
                buckets = table.BucketCount,
                count = table.Count,
                loadFactor = Math.Round(table.LoadFactor, 3),
                rehashCount = table.RehashCount,
                buildMs = Math.Round(hashBuildWatch.Elapsed.TotalMilliseconds, 3),
                largestBucket = table.BucketSizes().DefaultIfEmpty(0).Max()
            },
            missingTarget = missing
        });
    }

    /// <summary>إدخال 1000 عنصر: في منتصف مصفوفة (O(n) لكل إدخال) ضد أول قائمة مترابطة (O(1)).</summary>
    [HttpGet("insert")]
    public IActionResult Insert([FromQuery] int count = 1000)
    {
        if (count < 10 || count > 50000) count = 1000;

        var arrayWatch = System.Diagnostics.Stopwatch.StartNew();
        var list = new List<int>(count);
        for (var i = 0; i < count; i++) list.Insert(list.Count / 2, i);   // إزاحة كل العناصر
        arrayWatch.Stop();

        var linkedWatch = System.Diagnostics.Stopwatch.StartNew();
        var linked = new SinglyLinkedList<int>();
        for (var i = 0; i < count; i++) linked.AddFirst(i);              // تعديل مؤشر واحد
        linkedWatch.Stop();

        var arrayMs = arrayWatch.Elapsed.TotalMilliseconds;
        var linkedMs = linkedWatch.Elapsed.TotalMilliseconds;

        return Ok(new
        {
            n = count,
            results = new object[]
            {
                new { structure = "List<int> — Insert في المنتصف", complexity = "O(n) لكل إدخال",
                      elapsedMs = Math.Round(arrayMs, 3), operations = count },
                new { structure = "SinglyLinkedList — AddFirst", complexity = "O(1) لكل إدخال",
                      elapsedMs = Math.Round(linkedMs, 4), operations = count }
            },
            speedup = linkedMs > 0 ? Math.Round(arrayMs / linkedMs, 1) : 0,
            linkedCount = linked.Count
        });
    }

    /// <summary>ترتيب 7200 سجل: فقاعي O(n²) ضد دمج O(n log n) ضد سريع متوسط O(n log n).</summary>
    [HttpGet("sort")]
    public async Task<IActionResult> Sort([FromQuery] int count = 7200)
    {
        if (count < 10 || count > 20000) count = 7200;

        var gpas = await _db.Users
            .Where(u => u.Role == UserRole.Student)
            .OrderBy(u => u.Id)
            .Take(count)
            .Select(u => u.Gpa)
            .ToListAsync();

        if (gpas.Count == 0) return BadRequest(new { message = "مفيش بيانات للترتيب." });

        var bubbleData = gpas.ToArray();
        var mergeData = gpas.ToArray();
        var quickData = gpas.ToArray();
        Comparison<double> ascending = (a, b) => a.CompareTo(b);

        var bubble = SortAlgorithms.BubbleSort(bubbleData, ascending);
        var merge = SortAlgorithms.MergeSort(mergeData, ascending);
        var quick = SortAlgorithms.QuickSort(quickData, ascending);

        static object Row(SortStats stats) => new
        {
            algorithm = stats.Algorithm,
            n = stats.ItemCount,
            comparisons = stats.Comparisons,
            swaps = stats.Swaps,
            elapsedMs = Math.Round(stats.ElapsedMilliseconds, 2)
        };

        return Ok(new
        {
            n = gpas.Count,
            results = new[] { Row(bubble), Row(merge), Row(quick) },
            sortedCorrectly = mergeData.SequenceEqual(quickData) && mergeData.SequenceEqual(bubbleData)
        });
    }

    private static int capacityHint(int count) => Math.Max(101, count / 2);
}
