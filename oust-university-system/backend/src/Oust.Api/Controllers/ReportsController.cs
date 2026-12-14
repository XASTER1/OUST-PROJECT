using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oust.Api.Data.Excel;
using Oust.Api.Models;
using Oust.Api.Services;

namespace Oust.Api.Controllers;

/// <summary>
/// إدارة التقارير: كل تقرير له تعريف ثابت (الجداول اللي بيقرأ منها، الفلتر، ومين يشوفه)
/// والبيانات بتيجي من نفس ملف Excel. التعريفات دي هي نفسها الموجودة في شيت Reports،
/// فأي تقرير جديد يتضاف هنا الأول وبعدين في الشيت.
/// </summary>
[ApiController]
[Route("api/reports")]
[Authorize(Roles = "Admin,Doctor,Ta")]
public class ReportsController : ControllerBase
{
    private const string CurrentSemester = "خريف 2026";
    private readonly ExcelDataContext _db;

    public ReportsController(ExcelDataContext db) => _db = db;

    private sealed record ReportDefinition(string Key, string Name, string[] Tables, string Filter, string Audience);

    private static readonly ReportDefinition[] Catalog =
    {
        new("students-by-faculty", "توزيع الطلاب على الكليات", new[] { "Users", "Faculties" }, "Role = Student", "Admin"),
        new("gpa-distribution", "توزيع المعدلات التراكمية", new[] { "Users" }, "Role = Student", "Admin, Doctor"),
        new("course-results", "نتائج المقررات", new[] { "Enrollments", "GradeEntries", "GradeComponents", "Courses" }, "لكل مقرر", "Admin, Doctor, Ta"),
        new("staff-load", "توزيع الأحمال على الهيئة", new[] { "Sections", "Users" }, "لكل كلية", "Admin"),
        new("login-activity", "نشاط الدخول", new[] { "LoginSessions", "Users" }, "آخر 30 يوم", "Admin")
    };

    [HttpGet]
    public ActionResult<object> Index() => Ok(new
    {
        count = Catalog.Length,
        reports = Catalog.Select(r => new
        {
            key = r.Key,
            name = r.Name,
            tables = r.Tables,
            filter = r.Filter,
            audience = r.Audience,
            url = $"/api/reports/{r.Key}"
        })
    });

    [HttpGet("{key}")]
    public async Task<IActionResult> Run(string key)
    {
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "Student";

        switch (key)
        {
            case "students-by-faculty":
                if (role != "Admin") return Forbid();
                return Ok(new
                {
                    report = key,
                    generatedAt = DateTime.UtcNow,
                    rows = _db.Faculties.OrderBy(f => f.Id).Select(f => new
                    {
                        faculty = f.NameAr,
                        students = _db.Users.Count(u => u.Role == UserRole.Student && u.FacultyId == f.Id),
                        doctors = _db.Users.Count(u => u.Role == UserRole.Doctor && u.FacultyId == f.Id),
                        tas = _db.Users.Count(u => u.Role == UserRole.Ta && u.FacultyId == f.Id),
                        courses = _db.Courses.Count(c => c.FacultyId == f.Id),
                        sections = _db.Sections.Count(s => _db.Courses.Any(c => c.Id == s.CourseId && c.FacultyId == f.Id))
                    }).ToList()
                });

            case "gpa-distribution":
                if (role != "Admin" && role != "Doctor") return Forbid();
                var bands = new[] { (0.0, 2.0, "أقل من 2.00"), (2.0, 2.5, "2.00 – 2.49"), (2.5, 3.0, "2.50 – 2.99"), (3.0, 3.5, "3.00 – 3.49"), (3.5, 4.01, "3.50 – 4.00") };
                // نفس مصدر المعدل اللي الطالب شايفه: محسوب من الدرجات.
                var gpaIndex = GpaIndex.Build(_db, CurrentSemester);
                return Ok(new
                {
                    report = key,
                    generatedAt = DateTime.UtcNow,
                    rows = bands.Select(b => new
                    {
                        band = b.Item3,
                        students = _db.Users.Count(u => u.Role == UserRole.Student
                            && (gpaIndex.TryGetValue(u.Id, out var gv) ? (double)gv : (double)u.Gpa) >= b.Item1
                            && (gpaIndex.TryGetValue(u.Id, out var gv2) ? (double)gv2 : (double)u.Gpa) < b.Item2)
                    }).ToList()
                });

            case "course-results":
                var results = _db.Courses.OrderBy(c => c.Code).Select(course =>
                {
                    var entries = _db.Enrollments.Where(e => e.CourseId == course.Id)
                        .SelectMany(e => e.GradeEntries).Where(g => g.Score.HasValue).ToList();
                    var average = entries.Count == 0 ? 0 : Math.Round(entries.Average(g => (double)g.Score.Value), 2);
                    return new
                    {
                        course = course.Code,
                        name = course.NameAr,
                        gradedEntries = entries.Count,
                        averageScore = average
                    };
                }).ToList();

                return Ok(new { report = key, generatedAt = DateTime.UtcNow, rows = results });

            case "staff-load":
                if (role != "Admin") return Forbid();
                return Ok(new
                {
                    report = key,
                    generatedAt = DateTime.UtcNow,
                    rows = _db.Users.Where(u => u.Role == UserRole.Doctor || u.Role == UserRole.Ta)
                        .OrderBy(u => u.Role).ThenBy(u => u.Username)
                        .Select(u => new
                        {
                            code = u.Username,
                            name = u.FullName,
                            role = u.Role.ToString(),
                            lectures = _db.Lectures.Count(l => l.DoctorId == u.Id),
                            sections = _db.Sections.Count(s => s.TaId == u.Id)
                        }).ToList()
                });

            case "login-activity":
                if (role != "Admin") return Forbid();
                var since = DateTime.UtcNow.AddDays(-30);
                return Ok(new
                {
                    report = key,
                    generatedAt = DateTime.UtcNow,
                    rows = _db.LoginSessions.Where(s => s.IssuedAt >= since)
                        .OrderByDescending(s => s.IssuedAt)
                        .Take(200)
                        .Select(s => new
                        {
                            user = _db.Users.FirstOrDefault(u => u.Id == s.UserId)?.Username ?? s.UserId.ToString(),
                            issuedAt = s.IssuedAt,
                            active = s.IsActive && s.ExpiresAt > DateTime.UtcNow,
                            ip = s.IpAddress
                        }).ToList()
                });

            default:
                return NotFound(new { message = "التقرير غير موجود.", available = Catalog.Select(c => c.Key) });
        }
    }
}
