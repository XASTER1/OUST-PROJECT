using System.Globalization;
using System.Text;

namespace Oust.Api.Data.Excel;

/// <summary>
/// تطبيع النص العربي للبحث: توحيد الألف والهمزة والتاء المربوطة والياء،
/// وشيل التشكيل والمسافات الزيادة. كده «محمد» و«محمّد» و«احمد» و«أحمد» بيلاقوا نفس الناس.
/// </summary>
public static class ArabicSearch
{
    public static string Normalize(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;

        var text = value.Trim().ToLowerInvariant();
        var sb = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            switch (ch)
            {
                case 'أ': case 'إ': case 'آ': case 'ٱ': case 'ا':
                    sb.Append('ا'); break;
                case 'ة':
                    sb.Append('ه'); break;
                case 'ى':
                    sb.Append('ي'); break;
                case 'ؤ':
                    sb.Append('و'); break;
                case 'ئ':
                    sb.Append('ي'); break;
                case 'ـ':
                    break;
                case ' ':
                case '\t':
                    if (sb.Length > 0 && sb[^1] != ' ') sb.Append(' ');
                    break;
                default:
                    sb.Append(ch); break;
            }
        }
        return sb.ToString().Trim();
    }

    /// <summary>هل كل كلمة في البحث موجودة في النص؟ (بحث بالكلمات مش بالجملة كلها).</summary>
    public static bool Matches(string haystack, string query)
    {
        var target = Normalize(haystack);
        var needle = Normalize(query);
        if (needle.Length == 0) return true;
        foreach (var token in needle.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (!target.Contains(token, StringComparison.Ordinal)) return false;
        }
        return true;
    }
}
