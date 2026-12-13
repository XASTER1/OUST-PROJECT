using System.Globalization;

namespace Oust.Api.Data.Excel;

/// <summary>
/// تحويل قيم الخلايا من/إلى نص. كل التخزين في الشيت نصّي، والتحويل هنا في مكان واحد
/// عشان الأرقام والتواريخ تتفك بنفس الطريقة مهما كانت لغة الجهاز.
/// </summary>
public static class CellValues
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static string Text(object value)
    {
        if (value == null) return string.Empty;
        switch (value)
        {
            case string s: return s;
            case bool b: return b ? "1" : "0";
            case DateTime dt: return dt.ToString("yyyy-MM-dd HH:mm:ss", Inv);
            case decimal m: return m.ToString(Inv);
            case double d: return d.ToString("R", Inv);
            case int i: return i.ToString(Inv);
            case long l: return l.ToString(Inv);
            default: return Convert.ToString(value, Inv) ?? string.Empty;
        }
    }

    public static int Int(string raw, int fallback = 0) =>
        int.TryParse((raw ?? string.Empty).Trim(), NumberStyles.Integer, Inv, out var v) ? v : fallback;

    public static int? IntOrNull(string raw) =>
        int.TryParse((raw ?? string.Empty).Trim(), NumberStyles.Integer, Inv, out var v) ? v : (int?)null;

    public static decimal Decimal(string raw, decimal fallback = 0m) =>
        decimal.TryParse((raw ?? string.Empty).Trim(), NumberStyles.Number, Inv, out var v) ? v : fallback;

    public static decimal? DecimalOrNull(string raw) =>
        decimal.TryParse((raw ?? string.Empty).Trim(), NumberStyles.Number, Inv, out var v) ? v : (decimal?)null;

    public static double Double(string raw, double fallback = 0d) =>
        double.TryParse((raw ?? string.Empty).Trim(), NumberStyles.Float, Inv, out var v) ? v : fallback;

    public static bool Bool(string raw)
    {
        var t = (raw ?? string.Empty).Trim();
        if (t.Length == 0) return false;
        if (t == "1") return true;
        if (t == "0") return false;
        return bool.TryParse(t, out var v) && v;
    }

    public static DateTime Date(string raw, DateTime fallback)
    {
        var t = (raw ?? string.Empty).Trim();
        if (t.Length == 0) return fallback;
        if (DateTime.TryParse(t, Inv, DateTimeStyles.None, out var v)) return DateTime.SpecifyKind(v, DateTimeKind.Utc);
        return fallback;
    }

    public static DateTime? DateOrNull(string raw)
    {
        var t = (raw ?? string.Empty).Trim();
        if (t.Length == 0) return null;
        if (DateTime.TryParse(t, Inv, DateTimeStyles.None, out var v)) return DateTime.SpecifyKind(v, DateTimeKind.Utc);
        return null;
    }

    public static T Enum<T>(string raw, T fallback) where T : struct =>
        System.Enum.TryParse<T>((raw ?? string.Empty).Trim(), true, out var v) ? v : fallback;
}
