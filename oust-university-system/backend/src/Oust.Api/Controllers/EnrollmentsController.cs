using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oust.Api.Data;
using Oust.Api.Dtos;
using Oust.Api.Services;

namespace Oust.Api.Controllers;

[ApiController]
[Route("api/enrollments")]
[Authorize]
public class EnrollmentsController : ControllerBase
{
    private readonly AppDbContext _db;

    public EnrollmentsController(AppDbContext db) => _db = db;

    /// <summary>مقررات الطالب في الترم الحالي مع تفصيل الدرجات.</summary>
    [HttpGet("mine")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<List<StudentCourseDto>>> Mine()
    {
        var studentId = User.GetUserId();
        var enrollments = await _db.Enrollments
            .Include(e => e.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Components)
            .Include(e => e.Section).ThenInclude(s => s.Doctor)
            .Include(e => e.Section).ThenInclude(s => s.TeachingAssistant)
            .Include(e => e.GradeEntries)
            .Where(e => e.StudentId == studentId)
            .OrderBy(e => e.Id)
            .ToListAsync();

        return Ok(enrollments
            .Where(e => e.Section?.Course != null)
            .Select(e => Mappers.ToStudentCourseDto(e, e.Section.Course, e.Section))
            .ToList());
    }
}
