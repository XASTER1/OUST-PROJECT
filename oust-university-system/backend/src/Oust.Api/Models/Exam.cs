namespace Oust.Api.Models;

/// <summary>نوع الامتحان — الأنواع الخمسة اللي الأدمن بيدخلها.</summary>
public enum ExamType
{
    Final = 0,
    Midterm = 1,
    Practical = 2,
    Oral = 3,
    ProjectDelivery = 4
}

/// <summary>
/// امتحان لمقرر في كلية وفرقة وترم محددين. الطالب بيشوف بس امتحانات كليته وفرقته،
/// والفلترة بتتحقق في الـAPI نفسه مش في الواجهة.
/// </summary>
public class Exam
{
    public int Id { get; set; }

    public int FacultyId { get; set; }
    public int LevelNumber { get; set; }

    /// <summary>"1" أو "2" — ترم أول/تاني.</summary>
    public string Semester { get; set; } = "1";

    public int CourseId { get; set; }
    public ExamType Type { get; set; } = ExamType.Final;

    public DateTime ExamDate { get; set; }

    /// <summary>"HH:mm" — بيتخزن نص عشان يفضل مقروء في الملف.</summary>
    public string StartTime { get; set; } = "09:00";
    public string EndTime { get; set; } = "11:00";

    public string Room { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
