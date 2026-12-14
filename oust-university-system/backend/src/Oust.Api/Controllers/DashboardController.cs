using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oust.Api.Data.Excel;
using Oust.Api.Dtos;
using Oust.Api.Models;
using Oust.Api.Services;

namespace Oust.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly ExcelDataContext _db;
    private readonly IConfiguration _configuration;

    public DashboardController(ExcelDataContext db, IConfiguration configuration)
    {
        _db = db;
        _configuration = configuration;
    }

    [HttpGet]
    public async Task<ActionResult<DashboardDto>> Get()
    {
        var userId = User.GetUserId();
        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return Unauthorized();

        var semester = _configuration["Academy:Semester"] ?? "خريف 2026";
        var dashboard = new DashboardDto { Semester = semester };

        switch (user.Role)
        {
            case UserRole.Student:
                await FillStudentAsync(dashboard, user, semester);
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

    private async Task FillStudentAsync(DashboardDto dashboard, AppUser student, string semester)
    {
        var enrollments = await _db.Enrollments
            
            
            
            .Where(e => e.StudentId == student.Id)
            .ToListAsync();

        var items = enrollments
            .Where(e => e.Section?.Course != null)
            .Select(e => Mappers.ToStudentCourseDto(e, e.Section.Course, e.Section))
            .ToList();

        var creditHours = items.Sum(i => i.CreditHours);
        var average = items.Count == 0 ? 0m : items.Average(i => i.Percent);

        // المعدل يُحسب من الدرجات والساعات بسلم الكلية، مش من عمود Gpa المخزّن.
        var facultyCode = student.Faculty?.Code;
        var gpa = GpaService.Compute(enrollments, semester, facultyCode);
        var currentTermGraded = gpa.GradedCourses > 0 && gpa.SemesterGpa > 0m;

        dashboard.Stats.Add(new StatDto { Label = "المقررات المسجّلة", Value = items.Count, Foot = "الترم الحالي" });
        dashboard.Stats.Add(new StatDto { Label = "الساعات المعتمدة", Value = creditHours, Foot = "الحد الأقصى 18 ساعة" });
        // طالب لسه ماعندهوش درجات: شرطة بدل "0.0% تقدير F".
        dashboard.Stats.Add(items.Count == 0
            ? new StatDto { Label = "المتوسط الحالي", Value = "—", Foot = "يظهر بعد رصد الدرجات" }
            : new StatDto { Label = "المتوسط الحالي", Value = $"{average:F1}%", Foot = "تقدير " + FacultyScale.Grade(average, facultyCode).Letter });
        dashboard.Stats.Add(new StatDto
        {
            Label = "المعدل الفصلي",
            Value = currentTermGraded ? $"{gpa.SemesterGpa:F4}" : "—",
            Foot = currentTermGraded ? $"من 4.00 — {semester}" : "يظهر بعد رصد درجات الترم"
        });
        // التراكمي لا يُعرض قبل إتمام فصل دراسي: مع ترم واحد المعدل الفصلي هو كل ما يوجد.
        dashboard.Stats.Add(new StatDto
        {
            Label = "المعدل التراكمي",
            Value = gpa.TermsWithGrades >= 2 ? $"{gpa.CumulativeGpa:F4}" : "—",
            Foot = gpa.TermsWithGrades >= 2
                ? "من 4.00 — " + FacultyScale.Overall(gpa.CumulativeGpa, facultyCode)
                : "يظهر بعد إتمام أول فصل دراسي"
        });

        // الكارت ده للمحاضرات بس (مش السكاشن)، ومرتّب على أيام الأسبوع والوقت.
        string[] weekOrder = { "الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس" };
        var nextLectures = enrollments
            .Where(e => e.Section?.Lecture?.Course != null)
            .Select(e => e.Section!.Lecture!)
            .GroupBy(l => l.Id)
            .Select(g => g.First())
            .OrderBy(l => Array.IndexOf(weekOrder, l.Day) < 0 ? 99 : Array.IndexOf(weekOrder, l.Day))
            .ThenBy(l => l.StartTime)
            .Take(3)
            .ToList();

        dashboard.Cards.Add(new CardDto
        {
            Title = "أقرب محاضرة",
            Type = "schedule",
            Items = nextLectures.Select(l => new CardItemDto
            {
                Title = $"{l.Course!.Code} — {l.Course.NameAr}",
                Meta = $"{l.Day} {l.StartTime}-{l.EndTime} · {l.Room}"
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
        var isDoctor = staff.Role == UserRole.Doctor;

        var lectures = isDoctor
            ? _db.Lectures.Where(l => l.DoctorId == staff.Id).OrderBy(l => l.Id).ToList()
            : _db.Lectures.Where(l => l.Sections.Any(s => s.TaId == staff.Id)).OrderBy(l => l.Id).ToList();

        // نفس مجموعة /api/sections/mine بالحرف: الدكتور بيشوف سكاشن محاضراته،
        // والمعيد بيشوف سكاشنه، والاتنين من غير السكاشن اللي من غير مقرر.
        // كده رقم «Sections المسندة» على اللوحة بيساوي عدد السكاشن في شاشة السكاشن.
        var sections = (isDoctor
            ? lectures.SelectMany(l => l.Sections)
            : _db.Sections.Where(s => s.TaId == staff.Id).OrderBy(s => s.Id))
            .Where(s => s.Course != null)
            .ToList();

        var studentCount = sections.SelectMany(s => s.Enrollments).Select(e => e.StudentId).Distinct().Count();
        var courseCount = lectures.Select(l => l.CourseId).Distinct().Count();
        var rooms = await _db.ChatRooms.CountAsync(r => r.FacultyId == staff.FacultyId);

        dashboard.Stats.Add(new StatDto
        {
            Label = isDoctor ? "المحاضرات المسندة" : "Sections المسندة",
            Value = isDoctor ? lectures.Count : sections.Count,
            Foot = isDoctor ? "دكتور المادة" : "معيد Section"
        });
        if (isDoctor)
        {
            // الدكتور بيسأل عن السكاشن اللي تحت محاضراته، مش المحاضرات بس.
            dashboard.Stats.Add(new StatDto
            {
                Label = "Sections المسندة",
                Value = sections.Count,
                Foot = "تحت محاضراتك"
            });
        }
        dashboard.Stats.Add(new StatDto { Label = "عدد الطلاب", Value = studentCount, Foot = isDoctor ? "في Sections محاضراتك" : "في Sections" });
        dashboard.Stats.Add(new StatDto { Label = "المقررات", Value = courseCount, Foot = "مقررات الترم" });
        dashboard.Stats.Add(new StatDto { Label = "رومات الكلية", Value = rooms, Foot = "متاحة للمحادثة" });

        dashboard.Cards.Add(new CardDto
        {
            Title = isDoctor ? "محاضراتك" : "Sections",
            Type = "schedule",
            Items = isDoctor
                ? lectures.Take(5).Select(l => new CardItemDto
                {
                    Title = $"{l.Course?.Code} — {l.Course?.NameAr} · محاضرة {l.Id}",
                    Meta = $"{l.Day} {l.StartTime}-{l.EndTime} · {l.Room}"
                }).ToList()
                : sections.Take(5).Select(s => new CardItemDto
                {
                    Title = $"{s.Course?.Code} — {s.Course?.NameAr} · Section {s.Id}",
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

        var doctorCount = await _db.Users.CountAsync(u => u.Role == UserRole.Doctor);
        var taCount = await _db.Users.CountAsync(u => u.Role == UserRole.Ta);

        // كل تعليق تحت رقم لازم يفسّر الرقم اللي فوقه من الداتا نفسها، مش من ثوابت
        // في الكود: الكتالوج بيتغير، والتعليق الثابت بيكدب بعد أول تغيير.
        var facultyNames = faculties
            .Select(f => (f.NameAr ?? string.Empty).Replace("كلية ", string.Empty).Trim())
            .Where(n => n.Length > 0)
            .ToList();

        dashboard.Stats.Add(new StatDto
        {
            Label = "الكليات",
            Value = faculties.Count,
            Foot = facultyNames.Count > 0 ? string.Join(" · ", facultyNames) : "مفيش كليات مسجّلة"
        });

        var levelCount = _db.Levels.Count();
        var perLevel = levelCount == 0 ? studentCount : (int)Math.Round(studentCount / (double)levelCount);
        dashboard.Stats.Add(new StatDto { Label = "الطلاب", Value = studentCount, Foot = $"≈ {perLevel} طالب لكل فرقة" });

        // رقم الكارت = المقررات اللي فيها تسجيل فعلي، مش كل اللي في الكتالوج.
        // الكتالوج بيتعرض جنبه باسمه، والفرق بينهم (مقررات من غير تسجيل) بيبان كرقم لوحده
        // عشان الرقمين ما يتلخبطوش.
        var enrolledCourseCount = await _db.Enrollments.Select(e => e.CourseId).Distinct().CountAsync();
        var perFacultyCourses = await _db.Courses.GroupBy(c => c.FacultyId).Select(g => g.Count()).ToListAsync();
        var catalogOnly = Math.Max(0, courseCount - enrolledCourseCount);
        dashboard.Stats.Add(new StatDto
        {
            Label = "المقررات",
            Value = enrolledCourseCount,
            Foot = $"فيها تسجيل · الكتالوج {courseCount}"
                + (catalogOnly > 0 ? $" · {catalogOnly} من غير تسجيل" : string.Empty)
                + $" ({CourseCountFoot(courseCount, perFacultyCourses)})"
        });

        dashboard.Stats.Add(new StatDto
        {
            Label = "أعضاء هيئة التدريس",
            Value = staffCount,
            Foot = $"{doctorCount} دكتور · {taCount} معيد"
        });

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
                    Value = count.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    Percent = studentCount == 0 ? 0 : (int)Math.Round(count * 100.0 / studentCount)
                };
            }).ToList()
        });
    }

    /// <summary>
    /// تعليق رقم المقررات: لو كل كلية عندها نفس العدد بيقول العدد × عدد الكليات،
    /// ولو مختلف بيقول المدى. الرقم بيتحسب من الكتالوج الحالي فبيفضل صح بعد أي تغيير.
    /// </summary>
    private static string CourseCountFoot(int courseCount, List<int> perFaculty)
    {
        if (perFaculty.Count == 0)
            return "مفيش مقررات مسجّلة";

        var min = perFaculty.Min();
        var max = perFaculty.Max();
        if (min == max)
            return $"{min} مقرر لكل كلية × {perFaculty.Count} كليات";

        return $"من {min} لـ {max} مقرر لكل كلية · {perFaculty.Count} كليات";
    }
}
