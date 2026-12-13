namespace Oust.Api.Services;

/// <summary>
/// سياسة كلمة المرور المؤقتة: كل حساب طالب بيتولّد بكلمة مرور مؤقتة خاصة بيه
/// (مش كلمة موحّدة للفرقة): "Oust@" + آخر 4 حروف من كوده، مثال CS-1-0042 → Oust@0042.
/// الـSeed بيحفظ علامة TEMP$&lt;username&gt; بدل هاش، والـAPI بيرقّيها لـPBKDF2 عند أول دخول ناجح.
/// كده مفيش كلمة موحّدة، ومفيش هاش ضعيف مخزّن، ومفيش تكلفة 7200 هاش وقت التهيئة.
/// </summary>
public static class TempPasswordPolicy
{
    public const string Marker = "TEMP$";

    public static string For(string username)
    {
        var code = username ?? string.Empty;
        var tail = code.Length <= 4 ? code : code.Substring(code.Length - 4);
        return "Oust@" + tail;
    }

    public static bool IsTemporary(string storedHash) =>
        !string.IsNullOrEmpty(storedHash) && storedHash.StartsWith(Marker, StringComparison.Ordinal);

    public static string MarkerFor(string username) => Marker + username;

    /// <summary>
    /// كلمة المرور اللي بيبدأ بيها الحساب — للعرض في عمود InitialPassword في ملف الديمو فقط.
    /// الحساب الحقيقي بيعتمد على PasswordHash، والعمود ده بيتفرّغ قبل أي استخدام حقيقي.
    /// </summary>
    public static string DemoPasswordFor(string role, string username) => role switch
    {
        "Admin" => "Admin@2026",
        "Doctor" => "Doctor@2026",
        "Ta" => "Ta@2026",
        _ => For(username)
    };
}
