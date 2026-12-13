namespace Oust.Api.Data.Excel;

/// <summary>
/// بدائل غير متزامنة لدوال EF اللي الكود كان بيستخدمها. البيانات كلها في الذاكرة،
/// فالتنفيذ فوري — الـTask هنا شكل متوافق مع الكود القديم مش I/O حقيقي.
/// </summary>
public static class ExcelQueryExtensions
{
    public static Task<List<T>> ToListAsync<T>(this IEnumerable<T> source) => Task.FromResult(source.ToList());

    public static Task<T> FirstOrDefaultAsync<T>(this IEnumerable<T> source, Func<T, bool> predicate) =>
        Task.FromResult(source.FirstOrDefault(predicate));

    public static Task<T> FirstOrDefaultAsync<T>(this IEnumerable<T> source) => Task.FromResult(source.FirstOrDefault());

    public static Task<T> FirstAsync<T>(this IEnumerable<T> source, Func<T, bool> predicate) =>
        Task.FromResult(source.First(predicate));

    public static Task<int> CountAsync<T>(this IEnumerable<T> source) => Task.FromResult(source.Count());

    public static Task<int> CountAsync<T>(this IEnumerable<T> source, Func<T, bool> predicate) =>
        Task.FromResult(source.Count(predicate));

    public static Task<bool> AnyAsync<T>(this IEnumerable<T> source) => Task.FromResult(source.Any());

    public static Task<bool> AnyAsync<T>(this IEnumerable<T> source, Func<T, bool> predicate) =>
        Task.FromResult(source.Any(predicate));

    public static Task<Dictionary<TKey, T>> ToDictionaryAsync<T, TKey>(this IEnumerable<T> source, Func<T, TKey> key) =>
        Task.FromResult(source.ToDictionary(key));

    public static Task<Dictionary<TKey, TValue>> ToDictionaryAsync<T, TKey, TValue>(
        this IEnumerable<T> source, Func<T, TKey> key, Func<T, TValue> value) =>
        Task.FromResult(source.ToDictionary(key, value));

    public static Task<decimal> SumAsync<T>(this IEnumerable<T> source, Func<T, decimal> selector) =>
        Task.FromResult(source.Sum(selector));

    /// <summary>
    /// الـInclude في EF كان بيحمّل العلاقات. هنا العلاقات مبنية بالكامل عند التحميل،
    /// فالدالة دي موجودة بس عشان سطور الكود القديمة تفضل زي ما هي.
    /// </summary>
    public static IEnumerable<T> Include<T, TProp>(this IEnumerable<T> source, Func<T, TProp> path) => source;
}
