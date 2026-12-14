namespace Oust.Api.Models;

/// <summary>إنذار أكاديمي: الأدمن بيبعته لطالب في مقرر معيّن، والسبب حضور أو نتائج ضعيفة.</summary>
public class AcademicWarning
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;

    /// <summary>Attendance أو WeakResults.</summary>
    public string Reason { get; set; } = "Attendance";

    public string Note { get; set; } = string.Empty;
    public int CreatedById { get; set; }

    /// <summary>Admin أو Doctor أو Ta — مين اللي بعت الإنذار.</summary>
    public string CreatedByRole { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool SeenByStudent { get; set; }
}
