namespace Oust.Api.Dtos;

/// <summary>مقرر من منظور الطالب: السكشن + المكوّنات + المجموع والتقدير المحسوب.</summary>
public class StudentCourseDto
{
    public int EnrollmentId { get; set; }
    public int CourseId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public int CreditHours { get; set; }
    public List<ComponentDto> Components { get; set; } = new();
    public decimal Total { get; set; }
    public decimal Percent { get; set; }
    public string Letter { get; set; } = string.Empty;
    public decimal Points { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string SectionName { get; set; } = string.Empty;
    public string Day { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public string Room { get; set; } = string.Empty;
}

public class SectionDto
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string Day { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public string Room { get; set; } = string.Empty;
    public string DoctorName { get; set; } = string.Empty;
    public string TaName { get; set; } = string.Empty;
    public int CreditHours { get; set; }
}

public class RosterRowDto
{
    public int EnrollmentId { get; set; }
    public int StudentId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public List<ComponentDto> Components { get; set; } = new();
    public decimal Total { get; set; }
    public decimal Percent { get; set; }
    public string Letter { get; set; } = string.Empty;
}

public class RosterDto
{
    public SectionDto Section { get; set; }
    public CourseDto Course { get; set; }
    public List<RosterRowDto> Rows { get; set; } = new();
}

public class SaveGradeRequest
{
    public int EnrollmentId { get; set; }
    public int ComponentId { get; set; }
    public decimal? Score { get; set; }
}

/// <summary>طلب التراجع عن آخر تعديل لمكوّن درجة.</summary>
public class UndoGradeRequest
{
    public int EnrollmentId { get; set; }
    public int ComponentId { get; set; }
}
