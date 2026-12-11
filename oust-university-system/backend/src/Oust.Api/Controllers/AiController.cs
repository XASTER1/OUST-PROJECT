using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oust.Api.Data;
using Oust.Api.Dtos;
using Oust.Api.Models;
using Oust.Api.Services;

namespace Oust.Api.Controllers;

[ApiController]
[Route("api/ai")]
[Authorize]
public class AiController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AdvisorRequestQueue _queue;
    private readonly IConfiguration _configuration;

    public AiController(AppDbContext db, AdvisorRequestQueue queue, IConfiguration configuration)
    {
        _db = db;
        _queue = queue;
        _configuration = configuration;
    }

    /// <summary>
    /// المستشار الذكي: الطلب بيدخل طابور دائري (CircularQueue) وبعدين بيتنفذ بالترتيب،
    /// ولو الطابور مليان بنرفض بأدب. سياق الطالب بيتحسب من الداتابيز، والمتطلبات السابقة
    /// بتتحل بالعودية (PrerequisiteResolver) قبل الترشيح.
    /// </summary>
    [HttpPost("ask")]
    public async Task<ActionResult<AdvisorReply>> Ask([FromBody] AskRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Message))
            return BadRequest(new { message = "اكتب سؤالك." });

        var user = await _db.Users.Include(u => u.Faculty).Include(u => u.Level)
            .FirstOrDefaultAsync(u => u.Id == User.GetUserId());
        if (user == null) return Unauthorized();

        var context = await BuildContextAsync(user);

        if (!_queue.TryEnqueue(context, request.Message.Trim(), out var job))
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, new
            {
                message = "المستشار مشغول دلوقتي (طابور الطلبات مليان). جرّب تاني بعد لحظات.",
                pending = _queue.Pending,
                capacity = _queue.Capacity
            });
        }

        try
        {
            var reply = await job.Completion.Task.WaitAsync(TimeSpan.FromSeconds(30));
            Response.Headers["X-Advisor-Queue-Pending"] = _queue.Pending.ToString();
            return Ok(reply);
        }
        catch (TimeoutException)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "المستشار اتأخر في الرد. جرّب تاني." });
        }
    }

    /// <summary>حالة طابور المستشار — للعرض في صفحة هياكل البيانات.</summary>
    [HttpGet("queue")]
    public IActionResult QueueStatus() => Ok(new
    {
        capacity = _queue.Capacity,
        pending = _queue.Pending,
        processed = _queue.Processed,
        pendingIds = _queue.PendingIds()
    });

    private async Task<AdvisorContext> BuildContextAsync(AppUser user)
    {
        var context = new AdvisorContext
        {
            StudentName = user.FullName,
            LevelNumber = user.Level?.Number ?? 1,
            FacultyName = user.Faculty?.NameAr ?? string.Empty,
            MaxCreditHours = _configuration.GetValue("Academy:MaxCreditHours", 18)
        };

        if (!user.FacultyId.HasValue) return context;

        var courses = await _db.Courses
            .Where(c => c.FacultyId == user.FacultyId.Value)
            .OrderBy(c => c.LevelNumber).ThenBy(c => c.Code)
            .ToListAsync();

        context.Courses = courses.Select(c => new AdvisorCourse
        {
            Id = c.Id,
            Code = c.Code,
            NameAr = c.NameAr,
            CreditHours = c.CreditHours,
            LevelNumber = c.LevelNumber,
            Topics = c.Topics,
            PrerequisiteCode = c.PrerequisiteCode ?? string.Empty,
            Description = c.Description
        }).ToList();

        if (user.Role != UserRole.Student) return context;

        var enrollments = await _db.Enrollments
            .Include(e => e.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Components)
            .Include(e => e.GradeEntries)
            .Where(e => e.StudentId == user.Id)
            .ToListAsync();

        var items = enrollments
            .Where(e => e.Section?.Course != null)
            .Select(e => Mappers.ToStudentCourseDto(e, e.Section.Course, e.Section))
            .ToList();

        context.EnrolledCodes = items.Select(i => i.Code).Distinct().ToList();
        context.Grades = items.Select(i => new AdvisorGrade { CourseName = i.NameAr, Percent = i.Percent }).ToList();
        context.Sections = items.Select(i => new AdvisorSection
        {
            CourseCode = i.Code,
            Day = i.Day,
            StartTime = i.StartTime,
            EndTime = i.EndTime
        }).ToList();

        // حل المتطلبات بالعودية + memo: المقررات اللي متطلبها مش جاهز بتتحط في BlockedCodes
        var resolver = new PrerequisiteResolver(courses.Select(c => (c.Code, c.PrerequisiteCode ?? string.Empty)));
        var enrolledSet = new HashSet<string>(context.EnrolledCodes, StringComparer.OrdinalIgnoreCase);
        context.BlockedCodes = courses
            .Where(c => !enrolledSet.Contains(c.Code) && !string.IsNullOrWhiteSpace(c.PrerequisiteCode))
            .Where(c => !resolver.CanEnroll(c.Code, enrolledSet))
            .Select(c => c.Code)
            .ToList();

        return context;
    }
}
