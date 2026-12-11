namespace Oust.Api.Models;

/// <summary>درجة طالب في مكوّن واحد من مقرر.</summary>
public class GradeEntry
{
    public int Id { get; set; }

    public int EnrollmentId { get; set; }
    public Enrollment Enrollment { get; set; }

    public int ComponentId { get; set; }
    public GradeComponent Component { get; set; }

    /// <summary>null = لم تُرصد بعد.</summary>
    public decimal? Score { get; set; }

    public int? EnteredById { get; set; }
    public DateTime? EnteredAt { get; set; }
}
