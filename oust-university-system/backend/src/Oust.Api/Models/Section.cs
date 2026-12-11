namespace Oust.Api.Models;

/// <summary>سكشن (مجموعة) لمقرر: له دكتور ومعيد وموعد وقاعة.</summary>
public class Section
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public Course Course { get; set; }

    public int DoctorId { get; set; }
    public AppUser Doctor { get; set; }

    public int TaId { get; set; }
    public AppUser TeachingAssistant { get; set; }

    public string Day { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public string Room { get; set; } = string.Empty;
    public int Capacity { get; set; } = 60;

    public List<Enrollment> Enrollments { get; set; } = new();
}
