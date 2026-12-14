using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oust.Api.Data.Excel;
using Oust.Api.Dtos;
using Oust.Api.Models;
using Oust.Api.Services;

namespace Oust.Api.Controllers;

[ApiController]
[Route("api/courses")]
[Authorize]
public class CoursesController : ControllerBase
{
    private readonly ExcelDataContext _db;

    public CoursesController(ExcelDataContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<CourseDto>>> List()
    {
        var role = User.GetRole();
        var facultyId = User.GetFacultyId();

        // القايمة متحددة بالدور: الدكتور يشوف مقرراته اللي بيدرّسها، والمعيد مقررات سكاشنه،
        // والطالب مقرراته المسجّلة، والأدمن كل حاجة. قبل كده كانت كل مقررات الكلية بتظهر للكل.
        var query = _db.Courses.AsQueryable();
        var userId = User.GetUserId();

        switch (role)
        {
            case UserRole.Doctor:
            {
                var mine = _db.Lectures.Where(l => l.DoctorId == userId).Select(l => l.CourseId).Distinct().ToList();
                query = query.Where(c => mine.Contains(c.Id));
                break;
            }
            case UserRole.Ta:
            {
                var mine = _db.Sections.Where(s => s.TaId == userId).Select(s => s.CourseId).Distinct().ToList();
                query = query.Where(c => mine.Contains(c.Id));
                break;
            }
            case UserRole.Student:
            {
                var mine = _db.Enrollments.Where(e => e.StudentId == userId).Select(e => e.CourseId).Distinct().ToList();
                query = query.Where(c => mine.Contains(c.Id));
                break;
            }
            default:
                if (facultyId.HasValue)
                {
                    // الأدمن بيشوف الكل؛ لو اتحددت كلية في التوكن بنفلتر عليها.
                    var fac = facultyId.Value;
                    query = query.Where(c => c.FacultyId == fac);
                }
                break;
        }

        var courses = await query
            .OrderBy(c => c.FacultyId).ThenBy(c => c.LevelNumber).ThenBy(c => c.Code)
            .ToListAsync();

        var sectionCounts = await _db.Sections
            .GroupBy(s => s.CourseId)
            .Select(g => new { CourseId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CourseId, x => x.Count);

        return Ok(courses
            .Select(c => Mappers.ToCourseDto(c, sectionCounts.TryGetValue(c.Id, out var n) ? n : 0))
            .ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CourseDto>> GetById(int id)
    {
        var course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == id);
        if (course == null) return NotFound(new { message = "المقرر غير موجود." });

        var role = User.GetRole();
        var facultyId = User.GetFacultyId();
        if (role != UserRole.Admin && facultyId.HasValue && course.FacultyId != facultyId.Value)
            return Forbid();

        var sections = await _db.Sections.CountAsync(s => s.CourseId == course.Id);
        return Ok(Mappers.ToCourseDto(course, sections));
    }
}
