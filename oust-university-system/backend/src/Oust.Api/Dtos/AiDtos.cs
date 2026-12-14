namespace Oust.Api.Dtos;

public class AskRequest
{
    public string Message { get; set; } = string.Empty;
}

/// <summary>رد المستشار: نص أساسي + نقاط + اقتراحات أسئلة تالية.</summary>
public class AdvisorReply
{
    public string Intent { get; set; } = "help";
    public string Answer { get; set; } = string.Empty;
    public List<string> Bullets { get; set; } = new();
    public List<string> Suggestions { get; set; } = new();
}

/// <summary>سياق الطالب اللي بيتبني من قاعدة البيانات قبل ما المستشار يجاوب.</summary>
public class AdvisorContext
{
    public string StudentName { get; set; } = string.Empty;
    public int LevelNumber { get; set; } = 1;
    public string FacultyName { get; set; } = string.Empty;
    public string FacultyCode { get; set; } = string.Empty;
    public int MaxCreditHours { get; set; } = 18;
    public List<AdvisorCourse> Courses { get; set; } = new();
    public List<string> EnrolledCodes { get; set; } = new();
    public List<AdvisorSection> Sections { get; set; } = new();
    public List<AdvisorGrade> Grades { get; set; } = new();

    /// <summary>مقررات متطلبها السابق مش جاهز (محسوبة بالعودية في PrerequisiteResolver).</summary>
    public List<string> BlockedCodes { get; set; } = new();
}

public class AdvisorCourse
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public int CreditHours { get; set; }
    public int LevelNumber { get; set; }
    public string Topics { get; set; } = string.Empty;
    public string PrerequisiteCode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class AdvisorSection
{
    public string CourseCode { get; set; } = string.Empty;
    public string Day { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
}

public class AdvisorGrade
{
    public string CourseName { get; set; } = string.Empty;
    public decimal Percent { get; set; }
}
