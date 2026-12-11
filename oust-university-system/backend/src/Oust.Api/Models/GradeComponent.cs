namespace Oust.Api.Models;

/// <summary>مكوّن من مكوّنات درجة المقرر (كويزات / عملي / ميدتيرم / نهائي). مجموع الأوزان = 100.</summary>
public class GradeComponent
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public Course Course { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>وزن المكوّن في الدرجة النهائية (نسبة مئوية).</summary>
    public decimal Weight { get; set; }

    /// <summary>الدرجة العظمى للمكوّن.</summary>
    public decimal MaxScore { get; set; }

    public List<GradeEntry> Entries { get; set; } = new();
}
