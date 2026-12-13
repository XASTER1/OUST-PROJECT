namespace Oust.Api.Models;

/// <summary>
/// سكشن (مجموعة) تابع لمحاضرة: المعيد هو اللي بيدرّسه.
/// الدكتور مش بيدرّس سكشن — بيدرّس محاضرة (Lecture).
/// </summary>
public class Section
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public Course Course { get; set; }

    /// <summary>المحاضرة اللي السكشن تابع لها.</summary>
    public int LectureId { get; set; }
    public Lecture Lecture { get; set; }

    public int TaId { get; set; }
    public AppUser TeachingAssistant { get; set; }

    public string Day { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public string Room { get; set; } = string.Empty;
    public int Capacity { get; set; } = 60;

    public List<Enrollment> Enrollments { get; set; } = new();
}
