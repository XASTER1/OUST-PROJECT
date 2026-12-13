using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oust.Api.Data.Excel;
using Oust.Api.Dtos;
using Oust.Api.Services;

namespace Oust.Api.Controllers;

[ApiController]
[Route("api/enrollments")]
[Authorize]
public class EnrollmentsController : ControllerBase
{
    private readonly ExcelDataContext _db;

    public EnrollmentsController(ExcelDataContext db) => _db = db;

    /// <summary>مقررات الطالب في الترم الحالي مع تفصيل الدرجات.</summary>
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
}
