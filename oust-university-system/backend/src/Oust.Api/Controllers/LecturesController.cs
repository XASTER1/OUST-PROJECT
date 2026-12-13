using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oust.Api.Data.Excel;
using Oust.Api.Dtos;
using Oust.Api.Models;
using Oust.Api.Services;

namespace Oust.Api.Controllers;

/// <summary>
/// المحاضرات: الدكتور بيدرّس محاضرة، والمعيد بيدرّس سكشن تابع ليها.
/// </summary>
[ApiController]
[Route("api/lectures")]
[Authorize]
public class LecturesController : ControllerBase
{
    private readonly ExcelDataContext _db;

    public LecturesController(ExcelDataContext db) => _db = db;

    [HttpGet("mine")]
    public ActionResult<List<LectureDto>> Mine()
    {
        var userId = User.GetUserId();
        var role = User.GetRole();

        List<Lecture> lectures = role switch
        {
            UserRole.Doctor => _db.Lectures.Where(l => l.DoctorId == userId).OrderBy(l => l.Id).ToList(),
            UserRole.Admin => _db.Lectures.OrderBy(l => l.Id).ToList(),
            UserRole.Student => _db.Enrollments.Where(e => e.StudentId == userId)
                .Select(e => e.Section?.Lecture)
                .Where(l => l != null)
                .Distinct()
                .OrderBy(l => l.Id)
                .ToList(),
            _ => _db.Lectures.Where(l => l.Sections.Any(s => s.TaId == userId)).OrderBy(l => l.Id).ToList()
        };

        return Ok(lectures
            .Where(l => l.Course != null)
            .Select(l => Mappers.ToLectureDto(l, l.Course, l.Sections.Count,
                l.Sections.SelectMany(s => s.Enrollments).Select(e => e.StudentId).Distinct().Count()))
            .ToList());
    }
}
