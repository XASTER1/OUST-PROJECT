namespace Oust.Api.Services;

/// <summary>
/// الحسابات القديمة اللي اتولّدت بهاش مؤقت بادئه TEMP$ مبقاش يقبل الدخول؛
/// الحساب لازم يكون له هاش PBKDF2 حقيقي في PasswordHash.
/// </summary>
public static class TempPasswordPolicy
{
    public const string Marker = "TEMP$";

    public static bool IsTemporary(string storedHash) =>
        !string.IsNullOrEmpty(storedHash) && storedHash.StartsWith(Marker, StringComparison.Ordinal);

    public static string MarkerFor(string username) => Marker + username;

}
