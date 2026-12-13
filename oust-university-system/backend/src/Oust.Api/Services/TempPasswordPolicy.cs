namespace Oust.Api.Services;

/// <summary>
/// سياسة كلمة المرور: كلمة واحدة لكل حسابات الديمو (طالب/معيد/دكتور/أدمن) —
/// <see cref="SharedPassword"/> = Oust@2026. الـSeed بيحفظ هاش PBKDF2 حقيقي لها،
/// والعمود المقروء InitialPassword للعرض في ملف الديمو فقط وبيتفرّغ قبل أي استخدام حقيقي.
/// </summary>
public static class TempPasswordPolicy
{
    public const string Marker = "TEMP$";

    /// <summary>كلمة المرور الموحّدة لكل حسابات الديمو.</summary>
    public const string SharedPassword = "Oust@2026";

    public static string For(string username) => SharedPassword;

    public static bool IsTemporary(string storedHash) =>
        !string.IsNullOrEmpty(storedHash) && storedHash.StartsWith(Marker, StringComparison.Ordinal);

    public static string MarkerFor(string username) => Marker + username;

    /// <summary>
    /// كلمة المرور اللي بيبدأ بيها الحساب — للعرض في عمود InitialPassword في ملف الديمو فقط.
    /// الحساب الحقيقي بيعتمد على PasswordHash، والعمود ده بيتفرّغ قبل أي استخدام حقيقي.
    /// </summary>
    public static string DemoPasswordFor(string role, string username) => SharedPassword;
}
