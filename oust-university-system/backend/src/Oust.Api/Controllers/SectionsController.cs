using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oust.Api.Data;
using Oust.Api.Dtos;
using Oust.Api.Models;
using Oust.Api.Services;

namespace Oust.Api.Controllers;

[ApiController]
[Route("api/sections")]
[Authorize]
public class SectionsController : ControllerBase
{
    private readonly AppDbContext _db;

    public SectionsController(AppDbContext db) => _db = db;

    /// <summary>سكاشن المستخدم: الطالب بيشوف سكاشنه، والدكتور/المعيد سكاشنهم، والإدارة كل السكاشن.</summary>
    [HttpGet("mine")]
    public async Task<ActionResult<List<SectionDto>>> Mine()
    {
        var userId = User.GetUserId();
        var role = User.GetRole();

        List<Section> sections;
        if (role == UserRole.Student)
        {
            sections = await _db.Enrollments
                .Where(e => e.StudentId == userId)
                .Select(e => e.Section)
                .Include(s => s.Course)
                .Include(s => s.Doctor)
                .Include(s => s.TeachingAssistant)
                .ToListAsync();
        }
        else if (role == UserRole.Admin)
        {
            sections = await _db.Sections
                .Include(s => s.Course).Include(s => s.Doctor).Include(s => s.TeachingAssistant)
                .OrderBy(s => s.Id)
                .ToListAsync();
        }
        else
        {
            sections = await _db.Sections
                .Include(s => s.Course).Include(s => s.Doctor).Include(s => s.TeachingAssistant)
                .Where(s => role == UserRole.Doctor ? s.DoctorId == userId : s.TaId == userId)
                .OrderBy(s => s.Id)
                .ToListAsync();
        }

        return Ok(sections.Where(s => s.Course != null)
            .Select(s => Mappers.ToSectionDto(s, s.Course)).ToList());
    }

    /// <summary>كشف السكشن بالدرجات — للدكتور أو المعيد المسؤول أو الإدارة.</summary>
    [HttpGet("{id:int}/roster")]
    [Authorize(Roles = "Doctor,Ta,Admin")]
    public async Task<ActionResult<RosterDto>> Roster(int id)
    {
        var userId = User.GetUserId();
        var role = User.GetRole();

        var section = await _db.Sections
            .Include(s => s.Course).ThenInclude(c => c.Components)
            .Include(s => s.Doctor)
            .Include(s => s.TeachingAssistant)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (section == null || section.Course == null)
            return NotFound(new { message = "السكشن غير موجود." });

        if (role != UserRole.Admin && section.DoctorId != userId && section.TaId != userId)
            return Forbid();

        var enrollments = await _db.Enrollments
            .Include(e => e.Student)
            .Include(e => e.GradeEntries)
            .Where(e => e.SectionId == id)
            .OrderBy(e => e.Student.Username)
            .ToListAsync();

        var rows = enrollments.Select(enrollment =>
        {
            var scores = enrollment.GradeEntries
                .GroupBy(g => g.ComponentId)
                .ToDictionary(g => g.Key, g => g.First().Score);

            var components = section.Course.Components
                .OrderBy(c => c.Id)
                .Select(c => Mappers.ToComponentDto(c, scores.TryGetValue(c.Id, out var score) ? score : null))
                .ToList();

            var result = GradeCalculator.Compute(section.Course.Components, scores);

            return new RosterRowDto
            {
                EnrollmentId = enrollment.Id,
                StudentId = enrollment.StudentId,
                Code = enrollment.Student?.Username ?? string.Empty,
                FullName = enrollment.Student?.FullName ?? string.Empty,
                Components = components,
                Total = result.Total,
                Percent = result.Percent,
                Letter = result.Letter
            };
        }).ToList();

        return Ok(new RosterDto
        {
            Section = Mappers.ToSectionDto(section, section.Course),
            Course = Mappers.ToCourseDto(section.Course, 0),
            Rows = rows
        });
    }
}
