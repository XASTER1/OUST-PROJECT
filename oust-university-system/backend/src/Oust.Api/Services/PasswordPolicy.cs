namespace Oust.Api.Services;

/// <summary>
/// قواعد كلمة المرور في مكان واحد: 8 حروف على الأقل، وفيها حرف ورقم على الأقل،
/// ومش من الكلمات الشائعة. بترجع رسالة عربية واضحة عشان الواجهة تعرضها زي ما هي.
/// </summary>
public static class PasswordPolicy
{
    private static readonly string[] Banned =
    {
        "password", "12345678", "123456789", "qwerty123", "admin123", "oust@2026"
    };

    public static (bool Ok, string Message) Check(string password)
    {
        if (string.IsNullOrWhiteSpace(password)) return (false, "كلمة المرور مطلوبة.");
        if (password.Length < 8) return (false, "كلمة المرور الجديدة لازم 8 حروف على الأقل.");
        if (password.Length > 128) return (false, "كلمة المرور طويلة أكتر من اللازم (الحد 128 حرف).");
        if (!password.Any(char.IsLetter)) return (false, "كلمة المرور لازم فيها حرف واحد على الأقل.");
        if (!password.Any(char.IsDigit)) return (false, "كلمة المرور لازم فيها رقم واحد على الأقل.");
        if (Banned.Any(b => string.Equals(b, password.Trim(), StringComparison.OrdinalIgnoreCase)))
            return (false, "كلمة المرور دي شائعة جدًا. اختار كلمة تانية.");
        return (true, string.Empty);
    }
}
