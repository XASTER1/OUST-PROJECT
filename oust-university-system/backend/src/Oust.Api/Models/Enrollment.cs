namespace Oust.Api.Models;

/// <summary>تسجيل طالب في سكشن مقرر في ترم معيّن.</summary>
public class Enrollment
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public AppUser Student { get; set; }

    public int SectionId { get; set; }
    public Section Section { get; set; }

    public int CourseId { get; set; }
    public Course Course { get; set; }

    public string Semester { get; set; } = string.Empty;
    public EnrollmentStatus Status { get; set; } = EnrollmentStatus.Enrolled;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<GradeEntry> GradeEntries { get; set; } = new();
}
