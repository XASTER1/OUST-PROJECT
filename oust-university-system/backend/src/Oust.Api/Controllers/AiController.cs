using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oust.Api.Data.Excel;
using Oust.Api.Dtos;
using Oust.Api.Models;
using Oust.Api.Services;

namespace Oust.Api.Controllers;

[ApiController]
[Route("api/ai")]
[Authorize]
public class AiController : ControllerBase
{
    private readonly ExcelDataContext _db;
    private readonly AdvisorRequestQueue _queue;
    private readonly IConfiguration _configuration;

    public AiController(ExcelDataContext db, AdvisorRequestQueue queue, IConfiguration configuration)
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

        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Id == User.GetUserId());
        if (user == null) return Unauthorized();

        var context = await BuildContextAsync(user);

        if (!_queue.TryEnqueue(context, request.Message.Trim(), out var job))
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, new
            {
                message = "المستشار مشغول حاليًا بسبب كثرة الطلبات. يرجى المحاولة بعد قليل.",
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
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "تأخر المستشار في الرد. يرجى المحاولة مرة أخرى." });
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
            FacultyCode = user.Faculty?.Code ?? string.Empty,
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

    /// <summary>
    /// السطح الكامل للجزء الذكي: المزوّد الشغال، الموديل، الأدوات اللي المستشار بيستخدمها،
    /// والجداول اللي بيقرأ منها. ده اللي الواجهة والدوكس بيعتمدوا عليه.
    /// </summary>
    [HttpGet("capabilities")]
    [AllowAnonymous]
    public IActionResult Capabilities() => Ok(new
    {
        provider = HttpContext.RequestServices.GetRequiredService<AiAdvisorRouter>().ActiveProvider,
        externalEnabled = _configuration.GetValue("Ai:UseExternal", false),
        model = _configuration["Ai:Model"],
        timeoutSeconds = _configuration.GetValue("Ai:TimeoutSeconds", 20),
        tools = new object[]
        {
            new { name = "courses.list", description = "مقررات الكلية/الفرقة", tables = new[] { "Courses", "GradeComponents" } },
            new { name = "courses.prerequisites", description = "المتطلب السابق للمقرر", tables = new[] { "Courses" } },
            new { name = "grades.student", description = "درجات الطالب ومعدله", tables = new[] { "Enrollments", "GradeEntries", "GradeComponents" } },
            new { name = "schedule.student", description = "جدول الطالب", tables = new[] { "Sections", "Enrollments" } },
            new { name = "plan.suggest", description = "اقتراح مواد الترم الجاي حسب المتطلبات", tables = new[] { "Courses", "Enrollments" } },
            new { name = "faq.policy", description = "سياسات الجامعة (الحد الأقصى للساعات، الغياب)", tables = Array.Empty<string>() }
        },
        endpoints = new[]
        {
            "POST /api/ai/ask",
            "GET /api/ai/capabilities"
        },
        notes = "المستشار المحلي (rule-based) شغال من غير أي مفتاح. المزوّد الخارجي بيتفعّل بـAi:UseExternal=true وAi:ApiKey."
    });
}