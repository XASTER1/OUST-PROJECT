using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oust.Api.Data.Excel;
using Oust.Api.Dtos;
using Oust.Api.Models;
using Oust.Api.Services;

namespace Oust.Api.Controllers;

[ApiController]
[Route("api/grades")]
[Authorize]
public class GradesController : ControllerBase
{
    private readonly ExcelDataContext _db;
    private readonly GradeUndoService _undo;

    public GradesController(ExcelDataContext db, GradeUndoService undo)
    {
        _db = db;
        _undo = undo;
    }

    [HttpGet("mine")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<List<StudentCourseDto>>> Mine()
    {
        var studentId = User.GetUserId();
        var enrollments = await _db.Enrollments
            
            
            
            .Where(e => e.StudentId == studentId)
            .OrderBy(e => e.Id)
            .ToListAsync();

        return Ok(enrollments
            .Where(e => e.Section?.Course != null)
            .Select(e => Mappers.ToStudentCourseDto(e, e.Section.Course, e.Section))
            .ToList());
    }

    /// <summary>
    /// ملخص درجات الطالب: المتوسط والتقدير من نفس سلم الكلية اللي لوحة التحكم بتستخدمه.
    /// الواجهة ما بتحسبش التقدير بنفسها عشان الشاشتين ما يختلفوش.
    /// </summary>
    [HttpGet("summary")]
    [Authorize(Roles = "Student")]
    public ActionResult<object> Summary()
    {
        var studentId = User.GetUserId();
        var student = _db.Users.FirstOrDefault(u => u.Id == studentId);
        var facultyCode = student?.Faculty?.Code;
        var enrollments = _db.Enrollments.Where(e => e.StudentId == studentId).ToList();
        var items = enrollments
            .Where(e => e.Section?.Course != null)
            .Select(e => Mappers.ToStudentCourseDto(e, e.Section!.Course, e.Section!))
            .ToList();

        var average = items.Count == 0 ? 0m : items.Average(i => i.Percent);
        return Ok(new
        {
            courses = items.Count,
            credits = items.Sum(i => i.CreditHours),
            average = Math.Round(average, 1),
            letter = items.Count == 0 ? "—" : FacultyScale.Grade(average, facultyCode).Letter
        });
    }

    /// <summary>رصد درجة مكوّن. متاح لدكتور المادة أو معيد السكشن فقط. كل تعديل بيتحفظ في مكدس الـUndo.</summary>
    [HttpPost]
    [Authorize(Roles = "Doctor,Ta")]
    public async Task<IActionResult> Save([FromBody] SaveGradeRequest request)
    {
        if (request == null) return BadRequest(new { message = "طلب غير صالح." });

        var userId = User.GetUserId();
        var enrollment = await _db.Enrollments
            
            
            .FirstOrDefaultAsync(e => e.Id == request.EnrollmentId);

        // الصلاحية الأول: مينفعش حد يعرف وجود تسجيل من عدمه من غير ما يكون مسؤول عن السكشن
        if (enrollment == null || enrollment.Section == null)
            return Forbid();

        var isAllowed = enrollment.Section?.Lecture?.DoctorId == userId || enrollment.Section.TaId == userId;
        if (!isAllowed) return Forbid();

        var component = await _db.GradeComponents.FirstOrDefaultAsync(c => c.Id == request.ComponentId);
        if (component == null || component.CourseId != enrollment.CourseId)
            return BadRequest(new { message = "المكوّن لا يخص هذا المقرر." });

        if (request.Score.HasValue && (request.Score.Value < 0m || request.Score.Value > component.MaxScore))
            return BadRequest(new { message = $"يجب أن تكون الدرجة بين 0 و{component.MaxScore}." });

        var entry = enrollment.GradeEntries.FirstOrDefault(g => g.ComponentId == component.Id);
        var previousScore = entry?.Score;

        // مكدس الـUndo: بنحفظ القيمة القديمة قبل التعديل
        _undo.Record(new GradeUndoService.GradeEdit(
            enrollment.Id, component.Id, previousScore, userId, DateTime.UtcNow));

        if (entry == null)
        {
            entry = new GradeEntry { EnrollmentId = enrollment.Id, ComponentId = component.Id };
            _db.GradeEntries.Add(entry);
        }

        entry.Score = request.Score;
        entry.EnteredById = userId;
        entry.EnteredAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        // بنرجّع السطر محسوب من الخادم (المجموع والنسبة والتقدير) عشان الواجهة ما تحسبش التقدير بنفسها.
        var course = enrollment.Section!.Course!;
        var scores = enrollment.GradeEntries
            .GroupBy(g => g.ComponentId)
            .ToDictionary(g => g.Key, g => g.First().Score);
        var facultyCode = _db.Users.FirstOrDefault(u => u.Id == enrollment.StudentId)?.Faculty?.Code;
        var computed = GradeCalculator.Compute(course.Components, scores, facultyCode);

        return Ok(new
        {
            ok = true,
            enrollmentId = enrollment.Id,
            componentId = component.Id,
            score = entry.Score,
            total = computed.Total,
            percent = computed.Percent,
            letter = computed.Letter,
            undoDepth = _undo.Depth(enrollment.Id, component.Id)
        });
    }

    /// <summary>تراجع عن آخر تعديل على مكوّن — تطبيق الـStack (LIFO).</summary>
    [HttpPost("undo")]
    [Authorize(Roles = "Doctor,Ta")]
    public async Task<IActionResult> Undo([FromBody] UndoGradeRequest request)
    {
        if (request == null) return BadRequest(new { message = "طلب غير صالح." });

        var userId = User.GetUserId();
        var enrollment = await _db.Enrollments
            
            
            .FirstOrDefaultAsync(e => e.Id == request.EnrollmentId);

        // الصلاحية الأول: مينفعش حد يعرف وجود تسجيل من عدمه من غير ما يكون مسؤول عن السكشن
        if (enrollment == null || enrollment.Section == null)
            return Forbid();

        if (enrollment.Section?.Lecture?.DoctorId != userId && enrollment.Section.TaId != userId)
            return Forbid();

        if (!_undo.TryUndo(request.EnrollmentId, request.ComponentId, out var edit))
            return BadRequest(new { message = "لا يوجد تعديل سابق يمكن الرجوع عنه لهذا المكوّن." });

        var entry = enrollment.GradeEntries.FirstOrDefault(g => g.ComponentId == request.ComponentId);
        if (entry != null)
        {
            entry.Score = edit.PreviousScore;
            entry.EnteredById = userId;
            entry.EnteredAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        return Ok(new
        {
            ok = true,
            enrollmentId = request.EnrollmentId,
            componentId = request.ComponentId,
            restoredScore = edit.PreviousScore,
            remainingDepth = _undo.Depth(request.EnrollmentId, request.ComponentId)
        });
    }
}
