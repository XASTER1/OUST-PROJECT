using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oust.Api.Data;
using Oust.Api.Dtos;
using Oust.Api.Models;
using Oust.Api.Services;

namespace Oust.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _configuration;

    public DashboardController(AppDbContext db, IConfiguration configuration)
    {
        _db = db;
        _configuration = configuration;
    }

    [HttpGet]
    public async Task<ActionResult<DashboardDto>> Get()
    {
        var userId = User.GetUserId();
        var user = await _db.Users.Include(u => u.Faculty).Include(u => u.Level)
            .FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return Unauthorized();

        var semester = _configuration["Academy:Semester"] ?? "خريف 2026";
        var dashboard = new DashboardDto { Semester = semester };

        switch (user.Role)
        {
            case UserRole.Student:
                await FillStudentAsync(dashboard, user);
                break;
            case UserRole.Doctor:
            case UserRole.Ta:
                await FillStaffAsync(dashboard, user);
                break;
            default:
                await FillAdminAsync(dashboard);
                break;
        }

        return Ok(dashboard);
    }

    private async Task FillStudentAsync(DashboardDto dashboard, AppUser student)
    {
        var enrollments = await _db.Enrollments
            .Include(e => e.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Components)
            .Include(e => e.Section).ThenInclude(s => s.Doctor)
            .Include(e => e.GradeEntries)
            .Where(e => e.StudentId == student.Id)
            .ToListAsync();

        var items = enrollments
            .Where(e => e.Section?.Course != null)
            .Select(e => Mappers.ToStudentCourseDto(e, e.Section.Course, e.Section))
            .ToList();

        var creditHours = items.Sum(i => i.CreditHours);
        var average = items.Count == 0 ? 0m : items.Average(i => i.Percent);

        dashboard.Stats.Add(new StatDto { Label = "المقررات المسجّلة", Value = items.Count, Foot = "الترم الحالي" });
        dashboard.Stats.Add(new StatDto { Label = "الساعات المعتمدة", Value = creditHours, Foot = "الحد الأقصى 18 ساعة" });
        dashboard.Stats.Add(new StatDto { Label = "المتوسط الحالي", Value = $"{average:F1}%", Foot = "تقدير " + GradeCalculator.Letter(average).Letter });
        dashboard.Stats.Add(new StatDto { Label = "المعدل التراكمي", Value = $"{student.Gpa:F2}", Foot = "من 4.00" });

        dashboard.Cards.Add(new CardDto
        {
            Title = "أقرب محاضرة",
            Type = "schedule",
            Items = items.Take(3).Select(i => new CardItemDto
            {
                Title = $"{i.Code} — {i.NameAr}",
                Meta = $"{i.Day} {i.StartTime}-{i.EndTime} · {i.Room}"
            }).ToList()
        });

        dashboard.Cards.Add(new CardDto
        {
            Title = "ملاحظات",
            Type = "notice",
            Text = "المستشار الذكي جاهز يساعدك في شرح أي موضوع أو اختيار مواد الترم الجاي."
        });
    }

    private async Task FillStaffAsync(DashboardDto dashboard, AppUser staff)
    {
        var sections = await _db.Sections
            .Include(s => s.Course)
            .Include(s => s.Enrollments)
            .Where(s => staff.Role == UserRole.Doctor ? s.DoctorId == staff.Id : s.TaId == staff.Id)
            .ToListAsync();

        var studentCount = sections.SelectMany(s => s.Enrollments).Select(e => e.StudentId).Distinct().Count();
        var courseCount = sections.Select(s => s.CourseId).Distinct().Count();
        var rooms = await _db.ChatRooms.CountAsync(r => r.FacultyId == staff.FacultyId);

        dashboard.Stats.Add(new StatDto
        {
            Label = "السكاشن المسندة",
            Value = sections.Count,
            Foot = staff.Role == UserRole.Doctor ? "دكتور المادة" : "معيد السكشن"
        });
        dashboard.Stats.Add(new StatDto { Label = "عدد الطلاب", Value = studentCount, Foot = "في كل سكاشنك" });
        dashboard.Stats.Add(new StatDto { Label = "المقررات", Value = courseCount, Foot = "مقررات الترم" });
        dashboard.Stats.Add(new StatDto { Label = "رومات الكلية", Value = rooms, Foot = "متاحة للمحادثة" });

        dashboard.Cards.Add(new CardDto
        {
            Title = "سكاشنك",
            Type = "schedule",
            Items = sections.Take(5).Select(s => new CardItemDto
            {
                Title = $"{s.Course?.Code} — سكشن {s.Id}",
                Meta = $"{s.Day} {s.StartTime}-{s.EndTime} · {s.Room}"
            }).ToList()
        });
    }

    private async Task FillAdminAsync(DashboardDto dashboard)
    {
        var faculties = await _db.Faculties.OrderBy(f => f.Id).ToListAsync();
        var studentCount = await _db.Users.CountAsync(u => u.Role == UserRole.Student);
        var staffCount = await _db.Users.CountAsync(u => u.Role == UserRole.Doctor || u.Role == UserRole.Ta);
        var courseCount = await _db.Courses.CountAsync();

        dashboard.Stats.Add(new StatDto { Label = "الكليات", Value = faculties.Count, Foot = "هندسة · حاسبات · أعمال · صيدلة" });
        dashboard.Stats.Add(new StatDto { Label = "الطلاب", Value = studentCount, Foot = "450 طالب لكل فرقة" });
        dashboard.Stats.Add(new StatDto { Label = "المقررات", Value = courseCount, Foot = "4 فرق × 4 كليات" });
        dashboard.Stats.Add(new StatDto { Label = "أعضاء هيئة التدريس", Value = staffCount, Foot = "دكاترة ومعيدين" });

        var perFaculty = await _db.Users
            .Where(u => u.Role == UserRole.Student)
            .GroupBy(u => u.FacultyId)
            .Select(g => new { FacultyId = g.Key, Count = g.Count() })
            .ToListAsync();

        dashboard.Cards.Add(new CardDto
        {
            Title = "توزيع الطلاب على الكليات",
            Type = "bars",
            Items = faculties.Select(f =>
            {
                var match = perFaculty.FirstOrDefault(x => x.FacultyId == f.Id);
                var count = match == null ? 0 : match.Count;
                return new CardItemDto
                {
                    Label = f.NameAr,
                    Value = count.ToString("N0"),
                    Percent = studentCount == 0 ? 0 : (int)Math.Round(count * 100.0 / studentCount)
                };
            }).ToList()
        });
    }
}
