using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oust.Api.Data;
using Oust.Api.Dtos;
using Oust.Api.Models;
using Oust.Api.Services;

namespace Oust.Api.Controllers;

[ApiController]
[Route("api/grades")]
[Authorize]
public class GradesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly GradeUndoService _undo;

    public GradesController(AppDbContext db, GradeUndoService undo)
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
            .Include(e => e.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Components)
            .Include(e => e.Section).ThenInclude(s => s.Doctor)
            .Include(e => e.GradeEntries)
            .Where(e => e.StudentId == studentId)
            .OrderBy(e => e.Id)
            .ToListAsync();

        return Ok(enrollments
            .Where(e => e.Section?.Course != null)
            .Select(e => Mappers.ToStudentCourseDto(e, e.Section.Course, e.Section))
            .ToList());
    }

    /// <summary>رصد درجة مكوّن. متاح لدكتور المادة أو معيد السكشن فقط. كل تعديل بيتحفظ في مكدس الـUndo.</summary>
    [HttpPost]
    [Authorize(Roles = "Doctor,Ta")]
    public async Task<IActionResult> Save([FromBody] SaveGradeRequest request)
    {
        if (request == null) return BadRequest(new { message = "طلب غير صالح." });

        var userId = User.GetUserId();
        var enrollment = await _db.Enrollments
            .Include(e => e.Section)
            .Include(e => e.GradeEntries)
            .FirstOrDefaultAsync(e => e.Id == request.EnrollmentId);

        if (enrollment == null || enrollment.Section == null)
            return NotFound(new { message = "التسجيل غير موجود." });

        var isAllowed = enrollment.Section.DoctorId == userId || enrollment.Section.TaId == userId;
        if (!isAllowed) return Forbid();

        var component = await _db.GradeComponents.FirstOrDefaultAsync(c => c.Id == request.ComponentId);
        if (component == null || component.CourseId != enrollment.CourseId)
            return BadRequest(new { message = "المكوّن لا يخص هذا المقرر." });

        if (request.Score.HasValue && (request.Score.Value < 0m || request.Score.Value > component.MaxScore))
            return BadRequest(new { message = $"الدرجة لازم تكون بين 0 و{component.MaxScore}." });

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

        return Ok(new
        {
            ok = true,
            enrollmentId = enrollment.Id,
            componentId = component.Id,
            score = entry.Score,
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
            .Include(e => e.Section)
            .Include(e => e.GradeEntries)
            .FirstOrDefaultAsync(e => e.Id == request.EnrollmentId);

        if (enrollment == null || enrollment.Section == null)
            return NotFound(new { message = "التسجيل غير موجود." });

        if (enrollment.Section.DoctorId != userId && enrollment.Section.TaId != userId)
            return Forbid();

        if (!_undo.TryUndo(request.EnrollmentId, request.ComponentId, out var edit))
            return BadRequest(new { message = "مفيش تعديل سابق للرجوع عنه لهذا المكوّن." });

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
