using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oust.Api.Data;
using Oust.Api.Dtos;
using Oust.Api.Models;
using Oust.Api.Services;

namespace Oust.Api.Controllers;

[ApiController]
[Route("api/courses")]
[Authorize]
public class CoursesController : ControllerBase
{
    private readonly AppDbContext _db;

    public CoursesController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<CourseDto>>> List()
    {
        var role = User.GetRole();
        var facultyId = User.GetFacultyId();

        var query = _db.Courses.Include(c => c.Components).AsQueryable();
        if (role != UserRole.Admin && facultyId.HasValue)
        {
            query = query.Where(c => c.FacultyId == facultyId.Value);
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
        var course = await _db.Courses.Include(c => c.Components).FirstOrDefaultAsync(c => c.Id == id);
        if (course == null) return NotFound(new { message = "المقرر غير موجود." });

        var role = User.GetRole();
        var facultyId = User.GetFacultyId();
        if (role != UserRole.Admin && facultyId.HasValue && course.FacultyId != facultyId.Value)
            return Forbid();

        var sections = await _db.Sections.CountAsync(s => s.CourseId == course.Id);
        return Ok(Mappers.ToCourseDto(course, sections));
    }
}
