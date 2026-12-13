using System.Security.Cryptography;
using System.Text;

namespace Oust.Api.Data.Excel;

/// <summary>
/// تشفير الحقول الحسّاسة اللي بتتكتب في الشيت (IP وUser-Agent بتوع الجلسات).
/// AES-256-CBC بمفتاح من الإعدادات، وكل قيمة ليها IV عشوائي، والناتج:
/// ENC1:&lt;iv-base64&gt;:&lt;cipher-base64&gt;
/// لو القيمة مش مشفّرة (بيانات قديمة) بترجع زي ما هي.
/// </summary>
public sealed class ExcelEncryption
{
    private const string Prefix = "ENC1:";
    private readonly byte[] _key;

    public ExcelEncryption(IConfiguration configuration)
    {
        var raw = configuration["Excel:EncryptionKey"];
        if (string.IsNullOrWhiteSpace(raw))
        {
            raw = "OUST-dev-workbook-key-change-before-production";
        }

        // المفتاح لازم 32 بايت: بناخد SHA-256 لأي نص في الإعدادات.
        _key = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
    }

    public string Protect(string plain)
    {
        if (string.IsNullOrEmpty(plain)) return string.Empty;
        if (plain.StartsWith(Prefix, StringComparison.Ordinal)) return plain;

        using var aes = Aes.Create();
        aes.Key = _key;
        aes.GenerateIV();
        var encrypted = aes.EncryptCbc(Encoding.UTF8.GetBytes(plain), aes.IV, PaddingMode.PKCS7);
        return Prefix + Convert.ToBase64String(aes.IV) + ":" + Convert.ToBase64String(encrypted);
    }

    public string Unprotect(string stored)
    {
        if (string.IsNullOrEmpty(stored)) return string.Empty;
        if (!stored.StartsWith(Prefix, StringComparison.Ordinal)) return stored;

        var parts = stored.Substring(Prefix.Length).Split(':');
        if (parts.Length != 2) return stored;

        try
        {
            using var aes = Aes.Create();
            aes.Key = _key;
            aes.IV = Convert.FromBase64String(parts[0]);
            var plain = aes.DecryptCbc(Convert.FromBase64String(parts[1]), aes.IV, PaddingMode.PKCS7);
            return Encoding.UTF8.GetString(plain);
        }
        catch (Exception)
        {
            return string.Empty;
        }
    }
}
