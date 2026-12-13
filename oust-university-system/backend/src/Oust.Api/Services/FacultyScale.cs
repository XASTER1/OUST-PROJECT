namespace Oust.Api.Services;

/// <summary>
/// سلم التقديرات لكل كلية حسب دليل الإرشاد الأكاديمي (OUST Academic Advising Handbook).
/// الأربع كليات لا تستخدم نفس السلم، فالحساب لازم يمر من هنا بدل سلم واحد للجامعة.
/// المراجع: صيدلة ص.17، حاسبات ص.36، إدارة ص.53، هندسة ص.81 (نفس سلم الحاسبات).
/// </summary>
public static class FacultyScale
{
    public sealed record Band(decimal MinPercent, string Letter, decimal Points);

    /// <summary>كلية الصيدلة — النجاح من 60%.</summary>
    private static readonly Band[] Pharmacy =
    {
        new(95m, "A+", 4.0m), new(90m, "A", 3.8m), new(85m, "A-", 3.6m),
        new(82.5m, "B+", 3.4m), new(77.5m, "B", 3.2m), new(75m, "B-", 3.0m),
        new(72.5m, "C+", 2.8m), new(67.5m, "C", 2.6m), new(65m, "C-", 2.4m),
        new(62.5m, "D+", 2.2m), new(60m, "D", 2.0m), new(0m, "F", 0.0m)
    };

    /// <summary>كلية الحاسبات والذكاء الاصطناعي وكلية الهندسة — النجاح من 60%، وD من 60 إلى أقل من 64 بنقاط 0.0.</summary>
    private static readonly Band[] ComputersAndEngineering =
    {
        new(97m, "A+", 4.0m), new(93m, "A", 3.7m), new(89m, "A-", 3.3m),
        new(84m, "B+", 3.0m), new(80m, "B", 2.7m), new(76m, "B-", 2.3m),
        new(73m, "C+", 2.0m), new(70m, "C", 1.7m), new(67m, "C-", 1.3m),
        new(64m, "D+", 1.0m), new(60m, "D", 0.0m), new(0m, "F", 0.0m)
    };

    /// <summary>كلية الإدارة وريادة الأعمال — النجاح من 50% لا 60%.</summary>
    private static readonly Band[] Business =
    {
        new(90m, "A+", 4.0m), new(85m, "A", 3.75m), new(80m, "B+", 3.5m),
        new(75m, "B", 3.0m), new(65m, "C+", 2.5m), new(60m, "C", 2.0m),
        new(55m, "D+", 1.5m), new(50m, "D", 1.0m), new(0m, "F", 0.0m)
    };

    public static Band[] BandsFor(string? facultyCode) => (facultyCode ?? string.Empty).ToUpperInvariant() switch
    {
        "PHR" => Pharmacy,
        "BUS" => Business,
        "ENG" => ComputersAndEngineering,
        _ => ComputersAndEngineering
    };

    /// <summary>حد النجاح في المقرر لكل كلية (نسبة مئوية من مجموع درجات المقرر).</summary>
    public static decimal PassMark(string? facultyCode) => (facultyCode ?? string.Empty).ToUpperInvariant() switch
    {
        "BUS" => 50m,
        "PHR" => 60m,
        "ENG" => 60m,
        _ => 60m
    };

    /// <summary>التقدير والنقاط من النسبة، بسلم الكلية.</summary>
    public static (string Letter, decimal Points) Grade(decimal percent, string? facultyCode)
    {
        foreach (var band in BandsFor(facultyCode))
        {
            if (percent >= band.MinPercent) return (band.Letter, band.Points);
        }
        return ("F", 0.0m);
    }

    /// <summary>التقدير العام من المعدل التراكمي (حاسبات ص.37، إدارة ص.54).</summary>
    public static string Overall(decimal cgpa, string? facultyCode) => (facultyCode ?? string.Empty).ToUpperInvariant() switch
    {
        "BUS" => cgpa switch
        {
            >= 3.75m => "ممتاز",
            >= 3.0m => "جيد جدا",
            >= 2.5m => "جيد",
            >= 1.5m => "مقبول",
            _ => "ضعيف"
        },
        _ => cgpa switch
        {
            >= 3.5m => "ممتاز",
            >= 3.0m => "جيد جدا",
            >= 2.5m => "جيد",
            >= 2.0m => "مقبول",
            >= 1.0m => "ضعيف",
            _ => "ضعيف جدا"
        }
    };
}
