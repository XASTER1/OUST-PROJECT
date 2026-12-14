using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oust.Api.Data.Excel;
using Oust.Api.Models;
using Oust.Api.Services;

namespace Oust.Api.Controllers;

/// <summary>الإنذارات الأكاديمية: الأدمن أو مدرّس المادة يبعت إنذار، والطالب يشوفه في حسابه.</summary>
[ApiController]
[Route("api/warnings")]
[Authorize]
public class WarningsController : ControllerBase
{
    private readonly ExcelDataContext _db;
    public WarningsController(ExcelDataContext db) => _db = db;

    /// <summary>السكاشن اللي المستخدم ده مسموح له بيها في المادة: الأدمن كلها، الدكتور سكاشن محاضراته، المعيد سكاشنه.</summary>
    private List<int> AllowedSections(Course course)
    {
        var role = User.GetRole();
        var userId = User.GetUserId();

        var sections = _db.Sections.Where(s => s.CourseId == course.Id);
        if (role == UserRole.Doctor)
        {
            var myLectures = _db.Lectures.Where(l => l.CourseId == course.Id && l.DoctorId == userId)
                                         .Select(l => l.Id).ToList();
            sections = sections.Where(s => myLectures.Contains(s.LectureId));
        }
        else if (role == UserRole.Ta)
        {
            sections = sections.Where(s => s.TaId == userId);
        }
        return sections.Select(s => s.Id).ToList();
    }

    /// <summary>الأدمن لأي مادة، والدكتور أو المعيد لمادة بيدرّسها بس — والتحقق هنا في السيرفر.</summary>
    [HttpPost]
    [Authorize(Roles = "Admin,Doctor,Ta")]
    public async Task<IActionResult> Create([FromBody] CreateWarningRequest request)
    {
        if (request == null || request.StudentId <= 0)
            return BadRequest(new { message = "اختار الطالب." });

        var student = _db.Users.FirstOrDefault(u => u.Id == request.StudentId);
        if (student == null || student.Role != UserRole.Student)
            return BadRequest(new { message = "الطالب غير موجود." });

        var course = _db.Courses.FirstOrDefault(c => c.Code == request.CourseCode);
        if (course == null)
            return BadRequest(new { message = "اختار المادة." });

        var issuerId = User.GetUserId();
        var issuerRole = User.GetRole();
        var allowedSections = AllowedSections(course);
        if (allowedSections.Count == 0)
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "لا يمكنك إرسال إنذار في مادة لا تدرّسها." });

        var enrolled = _db.Enrollments.Any(e => e.StudentId == student.Id && allowedSections.Contains(e.SectionId));
        if (!enrolled)
            return BadRequest(new { message = "الطالب مش مسجّل في المادة دي عندك." });

        if (issuerRole == UserRole.Doctor &&
            !_db.Lectures.Any(l => l.CourseId == course.Id && l.DoctorId == issuerId))
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "لا يمكنك إرسال إنذار في مادة لا تدرّسها." });
        if (issuerRole == UserRole.Ta &&
            !_db.Sections.Any(s => s.CourseId == course.Id && s.TaId == issuerId))
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "لا يمكنك إرسال إنذار في مادة لا تدرّسها." });

        var reason = string.Equals(request.Reason, "WeakResults", StringComparison.OrdinalIgnoreCase)
            ? "WeakResults" : "Attendance";

        var warning = new AcademicWarning
        {
            StudentId = student.Id,
            CourseCode = course.Code,
            CourseName = course.NameAr,
            Reason = reason,
            Note = (request.Note ?? string.Empty).Trim(),
            CreatedById = issuerId,
            CreatedByRole = issuerRole.ToString(),
            CreatedAt = DateTime.UtcNow,
            SeenByStudent = false
        };
        _db.AcademicWarnings.Add(warning);

        var reasonText = reason == "Attendance" ? "بسبب الحضور" : "بسبب نتائج ضعيفة";
        _db.StudentNotices.Add(new StudentNotice
        {
            StudentId = student.Id,
            Kind = "Warning",
            Title = "إنذار أكاديمي — " + course.Code,
            Body = "عليك إنذار أكاديمي في مادة " + course.NameAr + " (" + course.Code + ") " + reasonText +
                   (warning.Note.Length > 0 ? ". " + warning.Note : "."),
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return Ok(new { ok = true, id = warning.Id, studentId = student.Id, courseCode = course.Code, reason });
    }

    /// <summary>الطلبة المسجّلين في مادة معيّنة والمسموح للمستخدم ده بيهم — البحث على السيرفر فوق كل طلبة المادة.</summary>
    [HttpGet("candidates")]
    [Authorize(Roles = "Admin,Doctor,Ta")]
    public IActionResult Candidates([FromQuery] string courseCode, [FromQuery] string? q, [FromQuery] int take = 200)
    {
        if (take < 1 || take > 500) take = 200;
        var course = _db.Courses.FirstOrDefault(c => c.Code == courseCode);
        if (course == null) return BadRequest(new { message = "اختار المادة." });

        var sections = AllowedSections(course);
        if (sections.Count == 0) return Ok(new { total = 0, returned = 0, rows = Array.Empty<object>() });

        var studentIds = _db.Enrollments
            .Where(e => sections.Contains(e.SectionId))
            .Select(e => e.StudentId)
            .Distinct()
            .ToList();

        var students = _db.Users
            .Where(u => u.Role == UserRole.Student && studentIds.Contains(u.Id))
            .ToList();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            students = students.Where(u => ArabicSearch.Matches(u.Username, term) || ArabicSearch.Matches(u.FullName, term)).ToList();
        }

        var total = students.Count;
        var rows = students
            .OrderBy(u => u.Username)
            .Take(take)
            .Select(u => new { studentId = u.Id, code = u.Username, fullName = u.FullName })
            .ToList();
        return Ok(new { total, returned = rows.Count, rows });
    }

    /// <summary>إنذارات طالب معيّن — للأدمن.</summary>
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public IActionResult List([FromQuery] int? studentId)
    {
        var users = _db.Users.ToDictionary(u => u.Id);
        var warnings = _db.AcademicWarnings
            .Where(w => studentId == null || w.StudentId == studentId)
            .OrderByDescending(w => w.CreatedAt)
            .Take(500)
            .ToList();

        var rows = warnings
            .Select(w => new
            {
                w.Id,
                w.StudentId,
                studentCode = users.TryGetValue(w.StudentId, out var student) ? student.Username : string.Empty,
                studentName = student?.FullName ?? string.Empty,
                w.CourseCode,
                w.CourseName,
                w.Reason,
                w.Note,
                w.CreatedAt,
                w.SeenByStudent,
                w.CreatedByRole,
                createdByCode = users.TryGetValue(w.CreatedById, out var issuer) ? issuer.Username : string.Empty,
                createdByName = issuer?.FullName ?? string.Empty
            })
            .ToList();
        return Ok(rows);
    }

    /// <summary>حذف إنذار وإشعاره — للأدمن بس، عشان تصحيح إنذار اتكتب بالغلط.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var warning = _db.AcademicWarnings.FirstOrDefault(w => w.Id == id);
        if (warning == null) return NotFound(new { message = "الإنذار غير موجود." });

        var title = "إنذار أكاديمي — " + warning.CourseCode;
        var notices = _db.StudentNotices
            .Where(n => n.StudentId == warning.StudentId && n.Kind == "Warning" && n.Title == title)
            .ToList();

        _db.AcademicWarnings.Remove(warning);
        foreach (var notice in notices) _db.StudentNotices.Remove(notice);
        await _db.SaveChangesAsync();

        return Ok(new { ok = true, removedWarning = id, removedNotices = notices.Count });
    }

    /// <summary>إنذارات الطالب نفسه.</summary>
    [HttpGet("mine")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> Mine()
    {
        var userId = User.GetUserId();
        var warnings = _db.AcademicWarnings
            .Where(w => w.StudentId == userId)
            .OrderByDescending(w => w.CreatedAt)
            .ToList();

        // أول ما الطالب يفتح الشاشة، الإنذارات بتتعلّم كمقروءة.
        var unseen = warnings.Where(w => !w.SeenByStudent).ToList();
        if (unseen.Count > 0)
        {
            foreach (var warning in unseen)
            {
                warning.SeenByStudent = true;
                _db.AcademicWarnings.Update(warning);
            }
            await _db.SaveChangesAsync();
        }

        var rows = warnings
            .Select(w => new { w.Id, w.CourseCode, w.CourseName, w.Reason, w.Note, w.CreatedAt, SeenByStudent = true })
            .ToList();
        return Ok(rows);
    }
}

public class CreateWarningRequest
{
    public int StudentId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string Reason { get; set; } = "Attendance";
    public string Note { get; set; } = string.Empty;
}
