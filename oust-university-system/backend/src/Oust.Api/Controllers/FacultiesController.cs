using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oust.Api.Data;
using Oust.Api.Dtos;
using Oust.Api.Models;

namespace Oust.Api.Controllers;

[ApiController]
[Route("api/faculties")]
[Authorize]
public class FacultiesController : ControllerBase
{
    private readonly AppDbContext _db;

    public FacultiesController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<FacultyDto>>> List()
    {
        var faculties = await _db.Faculties.Include(f => f.Levels).OrderBy(f => f.Id).ToListAsync();

        var studentsPerFaculty = await _db.Users
            .Where(u => u.Role == UserRole.Student)
            .GroupBy(u => u.FacultyId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        var studentsPerLevel = await _db.Users
            .Where(u => u.Role == UserRole.Student)
            .GroupBy(u => u.LevelId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        var coursesPerFaculty = await _db.Courses
            .GroupBy(c => c.FacultyId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        var staffPerFaculty = await _db.Users
            .Where(u => u.Role == UserRole.Doctor || u.Role == UserRole.Ta)
            .GroupBy(u => u.FacultyId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        var result = faculties.Select(f => new FacultyDto
        {
            Id = f.Id,
            Code = f.Code,
            NameAr = f.NameAr,
            NameEn = f.NameEn,
            Icon = f.Code,
            StudentCount = studentsPerFaculty.TryGetValue(f.Id, out var students) ? students : 0,
            CourseCount = coursesPerFaculty.TryGetValue(f.Id, out var courses) ? courses : 0,
            StaffCount = staffPerFaculty.TryGetValue(f.Id, out var staff) ? staff : 0,
            Levels = f.Levels.OrderBy(l => l.Number).Select(l => new LevelDto
            {
                Id = l.Id,
                Number = l.Number,
                NameAr = l.NameAr,
                StudentCount = studentsPerLevel.TryGetValue(l.Id, out var count) ? count : 0
            }).ToList()
        }).ToList();

        return Ok(result);
    }
}
