namespace Oust.Api.Dtos;

public class StatDto
{
    public string Label { get; set; } = string.Empty;
    public object Value { get; set; }
    public string Foot { get; set; } = string.Empty;
}

public class CardItemDto
{
    public string Title { get; set; } = string.Empty;
    public string Meta { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public int Percent { get; set; }
}

public class CardDto
{
    public string Title { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public List<CardItemDto> Items { get; set; } = new();
}

public class DashboardDto
{
    public List<StatDto> Stats { get; set; } = new();
    public List<CardDto> Cards { get; set; } = new();
    public string Semester { get; set; } = string.Empty;
}

public class UserRowDto
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int? FacultyId { get; set; }
    public string FacultyName { get; set; } = string.Empty;
    public int? LevelId { get; set; }
    public int? LevelNumber { get; set; }
    public bool Active { get; set; }
    public double Gpa { get; set; }
}

public class PagedUsersDto
{
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public List<UserRowDto> Rows { get; set; } = new();
}

public class CreateUserRequest
{
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = "Student";
    public int FacultyId { get; set; }
    public int? LevelId { get; set; }
    public string Code { get; set; }
}

public class RenameUserRequest
{
    public string FullName { get; set; } = string.Empty;
}

public class AssignStaffRequest
{
    public int StaffId { get; set; }
}

public class ResetPasswordRequest
{
    public string NewPassword { get; set; } = string.Empty;
}

public class OverviewDto
{
    public int Faculties { get; set; }
    public int Levels { get; set; }
    public int Students { get; set; }
    public int Staff { get; set; }
    public int Courses { get; set; }
    /// <summary>عدد المقررات اللي فيها تسجيل فعلي — الرقم اللي بيتعرض كرأس مال للكارت.</summary>
    public int CoursesWithEnrollments { get; set; }
    public int Sections { get; set; }
    public int Enrollments { get; set; }
    public int Rooms { get; set; }
    public int Messages { get; set; }
}

public class LevelDto
{
    public int Id { get; set; }
    public int Number { get; set; }
    public string NameAr { get; set; } = string.Empty;
    public int StudentCount { get; set; }
}

public class FacultyDto
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public int StudentCount { get; set; }
    public int CourseCount { get; set; }
    public int StaffCount { get; set; }
    public List<LevelDto> Levels { get; set; } = new();
}

public class BackupRestoreRequest
{
    public string File { get; set; } = string.Empty;
}

public class CourseContentItem
{
    public string Code { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string? Description { get; set; }
}

public class CourseContentRequest
{
    public List<CourseContentItem> Items { get; set; } = new();
}

public class SessionAttendanceRequest
{
    /// <summary>Lecture أو Section.</summary>
    public string Kind { get; set; } = "Lecture";
    public int RefId { get; set; }
    public DateTime SessionDate { get; set; } = DateTime.UtcNow;
}

public class SessionRestoreRequest
{
    public string Kind { get; set; } = "Lecture";
    public int RefId { get; set; }
    public DateTime SessionDate { get; set; } = DateTime.UtcNow;
    public List<SessionRestoreRow> Rows { get; set; } = new();
}

public class SessionRestoreRow
{
    public int StudentId { get; set; }
    public int SectionId { get; set; }
    public string Status { get; set; } = "Absent";
    public int? RecordedById { get; set; }
    public string RecordedByRole { get; set; } = string.Empty;
    public DateTime? RecordedAt { get; set; }
}
