namespace Oust.Api.Models;

/// <summary>مقرر دراسي داخل كلية وفرقة محددة، وله مكوّنات درجات ومتطلب سابق اختياري.</summary>
public class Course
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public int CreditHours { get; set; }

    public int FacultyId { get; set; }
    public Faculty Faculty { get; set; }

    public int LevelNumber { get; set; }

    public string Description { get; set; } = string.Empty;

    /// <summary>محاور المقرر مفصولة بـ | — يستخدمها المستشار الذكي في الشرح.</summary>
    public string Topics { get; set; } = string.Empty;

    public string PrerequisiteCode { get; set; } = string.Empty;

    public List<GradeComponent> Components { get; set; } = new();
    public List<Lecture> Lectures { get; set; } = new();
    public List<Section> Sections { get; set; } = new();

    public string[] TopicList()
    {
        if (string.IsNullOrWhiteSpace(Topics)) return Array.Empty<string>();
        return Topics.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
