using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oust.Api.Data.Excel;
using Oust.Api.Models;
using Oust.Api.Services;

namespace Oust.Api.Controllers;

/// <summary>
/// جدول الامتحانات. الأدمن بيدخل المواعيد الحقيقية، والطالب بيشوف امتحانات كليته وفرقته بس.
/// العزل (كلية + فرقة) متفرض هنا في الاستعلام، مش في الواجهة.
/// </summary>
[ApiController]
[Route("api/exams")]
[Authorize]
public class ExamsController : ControllerBase
{
    private readonly ExcelDataContext _db;

    public ExamsController(ExcelDataContext db) => _db = db;

    /// <summary>امتحانات الطالب: كليته وفرقته، من المقررات المسجّلة فعلاً.</summary>
    [HttpGet("mine")]
    [Authorize(Roles = "Student")]
    public IActionResult Mine()
    {
        var studentId = User.GetUserId();
        var student = _db.Users.FirstOrDefault(u => u.Id == studentId);
        if (student == null) return Unauthorized(new { message = "الجلسة منتهية." });

        var level = _db.Levels.FirstOrDefault(l => l.Id == student.LevelId);
        var levelNumber = level?.Number ?? 0;

        return Ok(BuildForStudent(studentId, student.FacultyId ?? 0, levelNumber));
    }

    /// <summary>
    /// نفس البيانات لكن بفلتر صريح. الطالب مسموح له بكليته وفرقته فقط — أي طلب تاني بيترفض (403).
    /// </summary>
    [HttpGet]
    public IActionResult List([FromQuery] int? facultyId, [FromQuery] int? level, [FromQuery] string? semester)
    {
        var role = User.GetRole();

        if (role == UserRole.Student)
        {
            var student = _db.Users.FirstOrDefault(u => u.Id == User.GetUserId());
            if (student == null) return Unauthorized(new { message = "الجلسة منتهية." });
            var ownLevel = _db.Levels.FirstOrDefault(l => l.Id == student.LevelId)?.Number ?? 0;

            // طلب فرقة أو كلية تانية بيترفض، مش بيترجع فاضي.
            if ((facultyId.HasValue && facultyId.Value != (student.FacultyId ?? 0)) ||
                (level.HasValue && level.Value != ownLevel))
                return Forbid();

            return Ok(BuildForStudent(student.Id, student.FacultyId ?? 0, ownLevel));
        }

        if (role != UserRole.Admin && role != UserRole.Doctor && role != UserRole.Ta)
            return Forbid();

        if (!facultyId.HasValue || !level.HasValue)
            return BadRequest(new { message = "الكلية والفرقة مطلوبين." });

        var rows = Filter(facultyId.Value, level.Value, semester)
            .Select(e => ToDto(e))
            .OrderBy(e => e.date).ThenBy(e => e.startTime)
            .ToList();

        return Ok(new { exams = rows, count = rows.Count });
    }

    /// <summary>
    /// قاعات النظام الفعلية (من جدول المحاضرات والسكاشن) — القاعة بتختار من القايمة دي بس.
    /// لو اتبعت تاريخ + من + إلى، بيرجّع القاعات الفاضية في الفترة دي بس (الفلترة على الخادم).
    /// </summary>
    [HttpGet("rooms")]
    public IActionResult Rooms([FromQuery] int? facultyId, [FromQuery] int? level,
        [FromQuery] string? semester, [FromQuery] string? date,
        [FromQuery] string? start, [FromQuery] string? end)
    {
        var all = _db.Sections.Select(s => s.Room)
            .Concat(_db.Lectures.Select(l => l.Room))
            .Where(r => r != null && r.Trim() != "")
            .Select(r => r.Trim())
            .Distinct()
            .OrderBy(r => r)
            .ToList();

        var filtered = false;
        var busy = new List<string>();

        if (!string.IsNullOrWhiteSpace(date) && !string.IsNullOrWhiteSpace(start) && !string.IsNullOrWhiteSpace(end)
            && DateTime.TryParseExact((date ?? "").Trim(), new[] { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd" },
                   CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            && TimeSpan.TryParse(start, out var s1) && TimeSpan.TryParse(end, out var e1) && e1 > s1)
        {
            filtered = true;
            var sameDay = _db.Exams.Where(x => x.ExamDate.Date == day.Date).ToList();
            foreach (var other in sameDay)
            {
                var os = TimeSpan.TryParse(other.StartTime, out var osv) ? osv : TimeSpan.Zero;
                var oe = TimeSpan.TryParse(other.EndTime, out var oev) ? oev : TimeSpan.Zero;
                if (s1 < oe && os < e1 && !string.IsNullOrWhiteSpace(other.Room))
                    busy.Add(other.Room.Trim());
            }
            busy = busy.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(r => r).ToList();
        }

        var rooms = filtered
            ? all.Where(r => !busy.Contains(r, StringComparer.OrdinalIgnoreCase)).ToList()
            : all;

        return Ok(new
        {
            rooms,
            count = rooms.Count,
            total = all.Count,
            filtered,
            busy
        });
    }

    /// <summary>إضافة امتحان — بيتحقق من تعارض الفرقة وتعارض القاعة قبل الحفظ.</summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public IActionResult Create([FromBody] ExamInput input)
    {
        var parsed = Validate(input, out var error, out var clash);
        if (parsed == null) return BadRequest(new { message = error, clash });

        var exam = new Exam
        {
            FacultyId = input.FacultyId,
            LevelNumber = input.Level,
            Semester = input.Semester,
            CourseId = input.CourseId,
            Type = parsed.Value.Type,
            ExamDate = parsed.Value.Date,
            StartTime = parsed.Value.Start,
            EndTime = parsed.Value.End,
            Room = (input.Room ?? string.Empty).Trim()
        };

        _db.Exams.Add(exam);
        _db.SaveChanges();
        return Ok(new { ok = true, id = exam.Id, exam = ToDto(exam) });
    }

    /// <summary>إدخال جماعي: سطر لكل امتحان — كود المقرر، النوع، التاريخ، من، إلى، القاعة.</summary>
    [HttpPost("bulk")]
    [Authorize(Roles = "Admin")]
    public IActionResult Bulk([FromBody] ExamBulkInput input)
    {
        if (input?.Text == null || string.IsNullOrWhiteSpace(input.Text))
            return BadRequest(new { message = "لا يوجد نص في الطلب." });

        var added = new List<object>();
        var errors = new List<object>();

        foreach (var raw in input.Text.Split('\n'))
        {
            var line = raw.Trim().Trim('\r');
            if (line.Length == 0) continue;

            var parts = line.Contains('\t') ? line.Split('\t') : line.Split(',');
            if (parts.Length < 6)
            {
                errors.Add(new { line, message = "السطر لازم يكون 6 أعمدة: كود المقرر، النوع، التاريخ، من، إلى، القاعة." });
                continue;
            }

            var code = parts[0].Trim();
            var course = _db.Courses.FirstOrDefault(c => c.Code == code && c.FacultyId == input.FacultyId && c.LevelNumber == input.Level);
            if (course == null)
            {
                errors.Add(new { line, message = "المقرر " + code + " مش موجود في الكلية والفرقة دول." });
                continue;
            }

            var item = new ExamInput
            {
                FacultyId = input.FacultyId,
                Level = input.Level,
                Semester = input.Semester,
                CourseId = course.Id,
                Type = parts[1].Trim(),
                Date = parts[2].Trim(),
                StartTime = parts[3].Trim(),
                EndTime = parts[4].Trim(),
                Room = parts[5].Trim()
            };

            var parsed = Validate(item, out var error, out var clash);
            if (parsed == null)
            {
                errors.Add(new { line, message = error, clash });
                continue;
            }

            var exam = new Exam
            {
                FacultyId = item.FacultyId,
                LevelNumber = item.Level,
                Semester = item.Semester,
                CourseId = course.Id,
                Type = parsed.Value.Type,
                ExamDate = parsed.Value.Date,
                StartTime = parsed.Value.Start,
                EndTime = parsed.Value.End,
                Room = item.Room
            };
            _db.Exams.Add(exam);
            added.Add(ToDto(exam));
        }

        if (added.Count > 0) _db.SaveChanges();
        return Ok(new { ok = errors.Count == 0, added = added.Count, skipped = errors.Count, exams = added, errors });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public IActionResult Delete(int id)
    {
        var exam = _db.Exams.FirstOrDefault(e => e.Id == id);
        if (exam == null) return NotFound(new { message = "الامتحان غير موجود." });
        _db.Exams.Remove(exam);
        _db.SaveChanges();
        return Ok(new { ok = true, removed = id });
    }

    /* ------------------------------ مساعدات ------------------------------ */

    private IEnumerable<Exam> Filter(int facultyId, int level, string? semester) =>
        _db.Exams.Where(e => e.FacultyId == facultyId && e.LevelNumber == level)
            .Where(e => string.IsNullOrWhiteSpace(semester) || e.Semester == semester);

    private object BuildForStudent(int studentId, int facultyId, int levelNumber)
    {
        var enrollments = _db.Enrollments.Where(e => e.StudentId == studentId).ToList();
        var courseIds = enrollments.Select(e => e.CourseId).Distinct().ToList();

        // العزل: كلية الطالب وفرقته فقط، وبس المقررات اللي هو مسجّل فيها.
        var exams = _db.Exams
            .Where(e => e.FacultyId == facultyId && e.LevelNumber == levelNumber && courseIds.Contains(e.CourseId))
            .OrderBy(e => e.ExamDate)
            .ToList();

        var today = DateTime.UtcNow.Date;
        var dtos = exams.Select(e =>
        {
            var dto = ToDto(e);
            dto.daysRemaining = (int)(e.ExamDate.Date - today).TotalDays;
            return dto;
        }).ToList();

        // تعارض لو طالب عنده امتحانين متداخلين في نفس اليوم
        foreach (var a in dtos)
        {
            foreach (var b in dtos)
            {
                if (a.id == b.id) continue;
                if (a.date != b.date) continue;
                if (string.CompareOrdinal(a.startTime, b.endTime) < 0 && string.CompareOrdinal(b.startTime, a.endTime) < 0)
                {
                    a.clashWith = string.IsNullOrEmpty(a.clashWith) ? b.courseCode : a.clashWith + ", " + b.courseCode;
                }
            }
        }

        var withExam = exams.Select(e => e.CourseId).Distinct().ToList();
        var notAnnounced = _db.Courses
            .Where(c => courseIds.Contains(c.Id) && !withExam.Contains(c.Id))
            .Select(c => new { courseCode = c.Code, courseName = c.NameAr })
            .ToList();

        return new
        {
            facultyId,
            level = levelNumber,
            count = dtos.Count,
            exams = dtos,
            notAnnounced,
            clashes = dtos.Count(d => !string.IsNullOrEmpty(d.clashWith))
        };
    }

    private ExamDto ToDto(Exam e)
    {
        var course = _db.Courses.FirstOrDefault(c => c.Id == e.CourseId);
        return new ExamDto
        {
            id = e.Id,
            courseCode = course?.Code ?? string.Empty,
            courseName = course?.NameAr ?? string.Empty,
            type = TypeLabel(e.Type),
            typeCode = e.Type.ToString(),
            date = e.ExamDate.ToString("dd/MM/yyyy"),
            dateIso = e.ExamDate.ToString("yyyy-MM-dd"),
            startTime = e.StartTime,
            endTime = e.EndTime,
            room = e.Room,
            semester = e.Semester,
            level = e.LevelNumber,
            facultyId = e.FacultyId
        };
    }

    private static string TypeLabel(ExamType type) => type switch
    {
        ExamType.Final => "فاينل",
        ExamType.Midterm => "ميدتيرم",
        ExamType.Practical => "عملي",
        ExamType.Oral => "شفوي",
        ExamType.ProjectDelivery => "تسليم مشروع",
        _ => type.ToString()
    };

    private (ExamType Type, DateTime Date, string Start, string End)? Validate(ExamInput input, out string error, out object? clash)
    {
        error = string.Empty;
        clash = null;

        if (!Enum.TryParse<ExamType>(input.Type ?? string.Empty, true, out var type) || !Enum.IsDefined(type))
        {
            error = "نوع الامتحان لازم يكون Final أو Midterm أو Practical أو Oral أو ProjectDelivery.";
            return null;
        }

        // التاريخ بيتقبل بصيغة يوم/شهر/سنة (اللي الأدمن بيقراها) أو ISO.
        var rawDate = (input.Date ?? string.Empty).Trim();
        var parsedOk = DateTime.TryParseExact(rawDate, new[] { "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "yyyy-MM-dd" },
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var date);
        if (!parsedOk && !DateTime.TryParse(rawDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
        {
            error = "التاريخ غير صالح (المطلوب يوم/شهر/سنة، مثال 15/01/2027).";
            return null;
        }

        var start = (input.StartTime ?? string.Empty).Trim();
        var end = (input.EndTime ?? string.Empty).Trim();
        if (!TimeSpan.TryParse(start, out var s) || !TimeSpan.TryParse(end, out var e2))
        {
            error = "الوقت غير صالح (المطلوب HH:mm).";
            return null;
        }
        if (e2 <= s)
        {
            error = "وقت النهاية لازم يكون بعد وقت البداية.";
            return null;
        }

        var course = _db.Courses.FirstOrDefault(c => c.Id == input.CourseId);
        if (course == null) { error = "المقرر غير موجود."; return null; }
        if (course.FacultyId != input.FacultyId || course.LevelNumber != input.Level)
        {
            error = "المقرر مش تابع للكلية والفرقة المختارين.";
            return null;
        }

        var roomName = (input.Room ?? string.Empty).Trim();
        if (roomName.Length == 0) { error = "القاعة مطلوبة."; return null; }
        var knownRooms = _db.Sections.Select(x => x.Room).Concat(_db.Lectures.Select(x => x.Room))
            .Where(r => r != null).Select(r => r.Trim()).Distinct().ToList();
        if (!knownRooms.Any(r => string.Equals(r, roomName, StringComparison.OrdinalIgnoreCase)))
        {
            error = "القاعة " + roomName + " مش موجودة في قاعات النظام.";
            return null;
        }

        var sameDay = _db.Exams
            .Where(x => x.ExamDate.Date == date.Date)
            .ToList();

        foreach (var other in sameDay)
        {
            var os = TimeSpan.TryParse(other.StartTime, out var osv) ? osv : TimeSpan.Zero;
            var oe = TimeSpan.TryParse(other.EndTime, out var oev) ? oev : TimeSpan.Zero;
            var overlaps = s < oe && os < e2;
            if (!overlaps) continue;

            if (other.FacultyId == input.FacultyId && other.LevelNumber == input.Level && other.Semester == input.Semester)
            {
                var oc = _db.Courses.FirstOrDefault(c => c.Id == other.CourseId);
                error = $"تعارض في الفرقة: {oc?.Code} عندها {TypeLabel(other.Type)} في نفس الوقت ({other.StartTime}-{other.EndTime}).";
                clash = new { kind = "level", examId = other.Id, courseCode = oc?.Code, startTime = other.StartTime, endTime = other.EndTime };
                return null;
            }

            if (!string.IsNullOrWhiteSpace(input.Room) &&
                string.Equals(other.Room?.Trim(), input.Room.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                var oc = _db.Courses.FirstOrDefault(c => c.Id == other.CourseId);
                error = $"القاعة {input.Room} محجوزة في نفس الوقت لـ{oc?.Code} ({other.StartTime}-{other.EndTime}).";
                clash = new { kind = "room", examId = other.Id, courseCode = oc?.Code, startTime = other.StartTime, endTime = other.EndTime };
                return null;
            }
        }

        return (type, date.Date, s.ToString(@"hh\:mm"), e2.ToString(@"hh\:mm"));
    }
}

public class ExamInput
{
    public int FacultyId { get; set; }
    public int Level { get; set; }
    public string Semester { get; set; } = "1";
    public int CourseId { get; set; }
    public string Type { get; set; } = "Final";
    public string Date { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public string Room { get; set; } = string.Empty;
}

public class ExamBulkInput
{
    public int FacultyId { get; set; }
    public int Level { get; set; }
    public string Semester { get; set; } = "1";
    public string Text { get; set; } = string.Empty;
}

public class ExamDto
{
    public int id { get; set; }
    public string courseCode { get; set; } = string.Empty;
    public string courseName { get; set; } = string.Empty;
    public string type { get; set; } = string.Empty;
    public string typeCode { get; set; } = string.Empty;
    public string date { get; set; } = string.Empty;
    public string dateIso { get; set; } = string.Empty;
    public string startTime { get; set; } = string.Empty;
    public string endTime { get; set; } = string.Empty;
    public string room { get; set; } = string.Empty;
    public string semester { get; set; } = "1";
    public int level { get; set; }
    public int facultyId { get; set; }
    public int daysRemaining { get; set; }
    public string clashWith { get; set; } = string.Empty;
}
