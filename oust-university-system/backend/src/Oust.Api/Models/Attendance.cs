namespace Oust.Api.Models;

/// <summary>حالة الحضور في محاضرة أو سكشن واحد.</summary>
public enum AttendanceStatus
{
    Present = 0,
    Absent = 1,
    Excused = 2
}

/// <summary>
/// سطر حضور: طالب في محاضرة (يسجّلها الدكتور) أو في سكشن (يسجّلها المعيد).
/// الطالب بيقرأ نسبته بس، ومش قادر يعدّل.
/// </summary>
public class Attendance
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public AppUser Student { get; set; }

    public int SectionId { get; set; }
    public Section Section { get; set; }

    /// <summary>Lecture أو Section.</summary>
    public string Kind { get; set; } = "Section";

    /// <summary>معرّف المحاضرة أو السكشن اللي الحضور بيتسجل عليه.</summary>
    public int RefId { get; set; }

    public DateTime SessionDate { get; set; } = DateTime.UtcNow;
    public AttendanceStatus Status { get; set; } = AttendanceStatus.Present;
    public int? RecordedById { get; set; }
    public string RecordedByRole { get; set; } = string.Empty;
    public DateTime? RecordedAt { get; set; }
}
