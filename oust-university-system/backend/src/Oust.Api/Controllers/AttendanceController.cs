using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oust.Api.Data.Excel;
using Oust.Api.Models;
using Oust.Api.Services;

namespace Oust.Api.Controllers;

/// <summary>
/// الحضور والغياب:
/// - الدكتور بيسجّل حضور المحاضرة، والمعيد بيسجّل حضور السكشن.
/// - الطالب بيشوف نسبته بس (ضد حد 75%) ومش قادر يسجّل أو يعدّل أي حاجة.
/// الجدول بيخزّن الغياب فقط (سطر لكل غيبة) والنسبة بتتحسب من عدد المحاضرات/السكاشن الكلي.
/// </summary>
[ApiController]
[Route("api/attendance")]
[Authorize]
public class AttendanceController : ControllerBase
{
    /// <summary>عدد محاضرات المقرر في الترم — المقام اللي بتتحسب بيه النسبة.</summary>
    public const int LectureSessionsPerCourse = 12;

    /// <summary>عدد سكاشن المقرر في الترم.</summary>
    public const int SectionSessionsPerCourse = 12;

    /// <summary>الحد الأدنى للحضور في الجامعة.</summary>
    public const double MinimumPercent = 75d;

    private readonly ExcelDataContext _db;

    public AttendanceController(ExcelDataContext db) => _db = db;

    /// <summary>نسبة الطالب في كل مقرر (محاضرة + سكشن) مقارنة بالحد الأدنى.</summary>
    [HttpGet("mine")]
    [Authorize(Roles = "Student")]
    public IActionResult Mine()
    {
        var studentId = User.GetUserId();
        var enrollments = _db.Enrollments.Where(e => e.StudentId == studentId).ToList();

        var rows = enrollments.Select(enrollment =>
        {
            var course = _db.Courses.FirstOrDefault(c => c.Id == enrollment.CourseId);
            var lectureAbsences = _db.Attendance.Count(a => a.StudentId == studentId && a.SectionId == enrollment.SectionId
                                                              && a.Kind == "Lecture" && a.Status == AttendanceStatus.Absent);
            var sectionAbsences = _db.Attendance.Count(a => a.StudentId == studentId && a.SectionId == enrollment.SectionId
                                                              && a.Kind == "Section" && a.Status == AttendanceStatus.Absent);

            var lectureExcused = _db.Attendance.Count(a => a.StudentId == studentId && a.SectionId == enrollment.SectionId
                                                              && a.Kind == "Lecture" && a.Status == AttendanceStatus.Excused);
            var sectionExcused = _db.Attendance.Count(a => a.StudentId == studentId && a.SectionId == enrollment.SectionId
                                                              && a.Kind == "Section" && a.Status == AttendanceStatus.Excused);

            var lecturePercent = Percent(lectureAbsences, LectureSessionsPerCourse);
            var sectionPercent = Percent(sectionAbsences, SectionSessionsPerCourse);

            // دليل الإرشاد ص.16: الغياب بعذر لا يُحسب غيابًا، لكن لو تجاوزت نسبة الغياب الكلية 25%
            // بسبب عذر مقبول، الطالب يُعد منسحبًا من المقرر وعليه إعادة تسجيله — لا راسبًا.
            var unexcusedRatio = (lectureAbsences + sectionAbsences) / (double)(LectureSessionsPerCourse + SectionSessionsPerCourse);
            var totalRatio = (lectureAbsences + sectionAbsences + lectureExcused + sectionExcused)
                             / (double)(LectureSessionsPerCourse + SectionSessionsPerCourse);
            var withdrawnForExcuse = totalRatio > 0.25d && unexcusedRatio <= 0.25d;

            return new
            {
                courseId = enrollment.CourseId,
                code = course?.Code ?? string.Empty,
                nameAr = course?.NameAr ?? string.Empty,
                lectureAbsences,
                lectureExcused,
                sectionExcused,
                withdrawnForExcuse,
                lectureSessions = LectureSessionsPerCourse,
                lecturePercent,
                sectionAbsences,
                sectionSessions = SectionSessionsPerCourse,
                sectionPercent,
                percent = Math.Round((lecturePercent + sectionPercent) / 2, 1),
                minimum = MinimumPercent,
                belowMinimum = (lecturePercent + sectionPercent) / 2 < MinimumPercent
            };
        }).ToList();

        return Ok(new
        {
            minimum = MinimumPercent,
            courses = rows,
            belowMinimumCount = rows.Count(r => r.belowMinimum)
        });
    }

    /// <summary>كشف حضور سكشن أو محاضرة — للدكتور أو المعيد المسؤول أو الإدارة.</summary>
    [HttpGet("section/{id:int}")]
    [Authorize(Roles = "Doctor,Ta,Admin")]
    public IActionResult ForSection(int id)
    {
        var userId = User.GetUserId();
        var role = User.GetRole();

        var section = _db.Sections.FirstOrDefault(s => s.Id == id);
        if (section == null) return NotFound(new { message = "Section غير موجود." });

        var isDoctorOfLecture = section.Lecture?.DoctorId == userId;
        var isTa = section.TaId == userId;
        if (role != UserRole.Admin && !isDoctorOfLecture && !isTa) return Forbid();

        var today = DateTime.UtcNow.Date;
        var rows = _db.Enrollments.Where(e => e.SectionId == id).Select(enrollment =>
        {
            var student = _db.Users.FirstOrDefault(u => u.Id == enrollment.StudentId);
            var lectureAbsences = _db.Attendance.Count(a => a.StudentId == enrollment.StudentId && a.SectionId == id
                                                            && a.Kind == "Lecture" && a.Status == AttendanceStatus.Absent);
            var sectionAbsences = _db.Attendance.Count(a => a.StudentId == enrollment.StudentId && a.SectionId == id
                                                            && a.Kind == "Section" && a.Status == AttendanceStatus.Absent);
            var lecturePercent = Percent(lectureAbsences, LectureSessionsPerCourse);
            var sectionPercent = Percent(sectionAbsences, SectionSessionsPerCourse);
            return new
            {
                enrollmentId = enrollment.Id,
                studentId = enrollment.StudentId,
                code = student?.Username ?? string.Empty,
                fullName = student?.FullName ?? string.Empty,
                lectureAbsences,
                sectionAbsences,
                lecturePercent,
                sectionPercent,
                percent = Math.Round((lecturePercent + sectionPercent) / 2, 1),
                belowMinimum = (lecturePercent + sectionPercent) / 2 < MinimumPercent,
                sessionStatus = StatusFor(enrollment.StudentId, enrollment.SectionId, "Section", enrollment.SectionId, today)
            };
        }).ToList();

        return Ok(new { sectionId = id, minimum = MinimumPercent, today = today.ToString("yyyy-MM-dd"), rows });
    }

    /// <summary>كشف حضور محاضرة كاملة (كل سكاشنها) — للدكتور صاحب المحاضرة أو الإدارة.</summary>
    [HttpGet("lecture/{id:int}")]
    [Authorize(Roles = "Doctor,Admin")]
    public IActionResult ForLecture(int id)
    {
        var userId = User.GetUserId();
        var role = User.GetRole();

        var lecture = _db.Lectures.FirstOrDefault(l => l.Id == id);
        if (lecture == null) return NotFound(new { message = "المحاضرة غير موجودة." });
        if (role != UserRole.Admin && lecture.DoctorId != userId) return Forbid();

        var today = DateTime.UtcNow.Date;
        var rows = lecture.Sections
            .SelectMany(section => _db.Enrollments.Where(e => e.SectionId == section.Id).Select(enrollment => new { section, enrollment }))
            .Select(pair =>
            {
                var student = _db.Users.FirstOrDefault(u => u.Id == pair.enrollment.StudentId);
                var lectureAbsences = _db.Attendance.Count(a => a.StudentId == pair.enrollment.StudentId && a.SectionId == pair.section.Id
                                                                  && a.Kind == "Lecture" && a.Status == AttendanceStatus.Absent);
                var sectionAbsences = _db.Attendance.Count(a => a.StudentId == pair.enrollment.StudentId && a.SectionId == pair.section.Id
                                                                  && a.Kind == "Section" && a.Status == AttendanceStatus.Absent);
                var lecturePercent = Percent(lectureAbsences, LectureSessionsPerCourse);
                var sectionPercent = Percent(sectionAbsences, SectionSessionsPerCourse);
                return new
                {
                    enrollmentId = pair.enrollment.Id,
                    sectionId = pair.section.Id,
                    studentId = pair.enrollment.StudentId,
                    code = student?.Username ?? string.Empty,
                    fullName = student?.FullName ?? string.Empty,
                    lectureAbsences,
                    sectionAbsences,
                    lecturePercent,
                    sectionPercent,
                    percent = Math.Round((lecturePercent + sectionPercent) / 2, 1),
                    belowMinimum = (lecturePercent + sectionPercent) / 2 < MinimumPercent,
                    sessionStatus = StatusFor(pair.enrollment.StudentId, pair.section.Id, "Lecture", pair.section.LectureId, today)
                };
            })
            .OrderBy(r => r.code)
            .ToList();

        return Ok(new { lectureId = id, minimum = MinimumPercent, today = today.ToString("yyyy-MM-dd"), rows });
    }

    /// <summary>حالة الطالب في جلسة النهاردة (Present / Absent / Excused) أو null لو لسه مفيش تسجيل.</summary>
    private string StatusFor(int studentId, int sectionId, string kind, int refId, DateTime date)
    {
        var row = _db.Attendance.FirstOrDefault(a => a.StudentId == studentId && a.SectionId == sectionId
                                                     && a.Kind == kind && a.RefId == refId && a.SessionDate.Date == date);
        return row?.Status.ToString();
    }

    /// <summary>
    /// تسجيل غياب أو حضور. الدكتور للمحاضرة بس، والمعيد للسكشن بس،
    /// والطالب ممنوع تمامًا (403 من الـAuthorize).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Doctor,Ta")]
    public async Task<IActionResult> Record([FromBody] RecordAttendanceRequest request)
    {
        if (request == null) return BadRequest(new { message = "طلب غير صالح." });

        var userId = User.GetUserId();
        var role = User.GetRole();

        var enrollment = _db.Enrollments.FirstOrDefault(e => e.Id == request.EnrollmentId);
        if (enrollment == null) return NotFound(new { message = "التسجيل غير موجود." });

        var section = _db.Sections.FirstOrDefault(s => s.Id == enrollment.SectionId);
        if (section == null) return NotFound(new { message = "Section غير موجود." });

        // النوع لازم يكون معروف: مفيش تحويل صامت لقيمة تانية
        if (!string.Equals(request.Kind, "Lecture", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(request.Kind, "Section", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "نوع الحضور لازم يكون Lecture أو Section." });

        var kind = string.Equals(request.Kind, "Lecture", StringComparison.OrdinalIgnoreCase) ? "Lecture" : "Section";

        if (role == UserRole.Doctor)
        {
            if (kind != "Lecture")
                return BadRequest(new { message = "الدكتور بيسجّل حضور المحاضرة فقط. Section للمعيد." });
            if (section.Lecture?.DoctorId != userId)
                return Forbid();
        }
        else
        {
            if (kind != "Section")
                return BadRequest(new { message = "المعيد بيسجّل حضور Section فقط. المحاضرة للدكتور." });
            if (section.TaId != userId)
                return Forbid();
        }

        if (!Enum.TryParse<AttendanceStatus>(request.Status, true, out var parsed) || !Enum.IsDefined(parsed))
            return BadRequest(new { message = "حالة الحضور لازم تكون Present أو Absent أو Excused." });
        var status = parsed;

        var refId = kind == "Lecture" ? section.LectureId : section.Id;

        // سطر واحد لكل طالب في كل جلسة: لو موجود بيتحدّث بدل ما يتكرر
        var existing = _db.Attendance.FirstOrDefault(a =>
            a.StudentId == enrollment.StudentId && a.SectionId == section.Id && a.Kind == kind &&
            a.RefId == refId && a.SessionDate.Date == request.SessionDate.Date);

        if (existing == null)
        {
            existing = new Attendance
            {
                StudentId = enrollment.StudentId,
                SectionId = section.Id,
                Kind = kind,
                RefId = refId,
                SessionDate = request.SessionDate.Date
            };
            _db.Attendance.Add(existing);
        }

        existing.Status = status;
        existing.RecordedById = userId;
        existing.RecordedByRole = role.ToString();
        existing.RecordedAt = DateTime.UtcNow;
        _db.Attendance.Update(existing);

        await _db.SaveChangesAsync();

        return Ok(new
        {
            ok = true,
            studentId = enrollment.StudentId,
            sectionId = section.Id,
            kind,
            sessionDate = existing.SessionDate,
            status = existing.Status.ToString(),
            recordedBy = userId
        });
    }

    /// <summary>
    /// تسجيل حضور/غياب لمجموعة طلبة مرة واحدة (زر «الكل حاضر» / «الكل غائب»).
    /// بيمر على نفس منطق التسجيل الفردي بالحرف، والفرق الوحيد إن الحفظ بيحصل مرة واحدة.
    /// </summary>
    [HttpPost("bulk")]
    [Authorize(Roles = "Doctor,Ta")]
    public async Task<IActionResult> RecordBulk([FromBody] BulkAttendanceRequest request)
    {
        if (request?.Items == null || request.Items.Count == 0)
            return BadRequest(new { message = "مفيش طلبة في الطلب." });

        var userId = User.GetUserId();
        var role = User.GetRole();
        if (!string.Equals(request.Kind, "Lecture", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(request.Kind, "Section", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "نوع الحضور لازم يكون Lecture أو Section." });

        var kind = string.Equals(request.Kind, "Lecture", StringComparison.OrdinalIgnoreCase) ? "Lecture" : "Section";
        var saved = 0;
        var skipped = 0;

        foreach (var item in request.Items)
        {
            var enrollment = _db.Enrollments.FirstOrDefault(e => e.Id == item.EnrollmentId);
            if (enrollment == null) { skipped++; continue; }
            var section = _db.Sections.FirstOrDefault(s => s.Id == enrollment.SectionId);
            if (section == null) { skipped++; continue; }

            var allowed = role == UserRole.Doctor
                ? kind == "Lecture" && section.Lecture?.DoctorId == userId
                : kind == "Section" && section.TaId == userId;
            if (!allowed) { skipped++; continue; }

            if (!Enum.TryParse<AttendanceStatus>(item.Status, true, out var parsed) || !Enum.IsDefined(parsed))
                return BadRequest(new { message = "حالة الحضور لازم تكون Present أو Absent أو Excused." });
            var status = parsed;
            var refId = kind == "Lecture" ? section.LectureId : section.Id;
            var date = item.SessionDate.Date;

            var existing = _db.Attendance.FirstOrDefault(a =>
                a.StudentId == enrollment.StudentId && a.SectionId == section.Id && a.Kind == kind &&
                a.RefId == refId && a.SessionDate.Date == date);

            if (existing == null)
            {
                existing = new Attendance
                {
                    StudentId = enrollment.StudentId,
                    SectionId = section.Id,
                    Kind = kind,
                    RefId = refId,
                    SessionDate = date
                };
                _db.Attendance.Add(existing);
            }

            existing.Status = status;
            existing.RecordedById = userId;
            existing.RecordedByRole = role.ToString();
            existing.RecordedAt = DateTime.UtcNow;
            _db.Attendance.Update(existing);
            saved++;
        }

        await _db.SaveChangesAsync();
        return Ok(new { ok = true, saved, skipped, kind });
    }

    /// <summary>
    /// تراجع عن تسجيل الحضور: بيمسح سطور الحضور المحفوظة لنفس النطاق (محاضرة أو سكشن)
    /// في نفس التاريخ، فالطلبة بيرجعوا لحالة «مفيش تسجيل» والزر الجماعي يشتغل من الأول.
    /// الحذف بيتسجل في سجل الداتا (مين عمل التراجع وامتى) + سطر ملخّص بالعدد والنطاق.
    /// </summary>
    [HttpPost("undo")]
    [Authorize(Roles = "Doctor,Ta")]
    public async Task<IActionResult> Undo([FromBody] UndoAttendanceRequest request)
    {
        if (request == null) return BadRequest(new { message = "طلب غير صالح." });

        var userId = User.GetUserId();
        var role = User.GetRole();

        var kind = string.Equals(request.Kind, "Lecture", StringComparison.OrdinalIgnoreCase) ? "Lecture"
            : string.Equals(request.Kind, "Section", StringComparison.OrdinalIgnoreCase) ? "Section"
            : null;
        if (kind == null) return BadRequest(new { message = "نوع الحضور لازم يكون Lecture أو Section." });

        var date = request.SessionDate.Date;
        var refId = request.RefId;
        string courseLabel;

        if (kind == "Lecture")
        {
            var lecture = _db.Lectures.FirstOrDefault(l => l.Id == refId);
            if (lecture == null) return NotFound(new { message = "المحاضرة غير موجودة." });
            if (role != UserRole.Doctor || lecture.DoctorId != userId) return Forbid();
            courseLabel = $"{lecture.Course?.Code} — {lecture.Course?.NameAr} · محاضرة {lecture.Id}";
        }
        else
        {
            var section = _db.Sections.FirstOrDefault(s => s.Id == refId);
            if (section == null) return NotFound(new { message = "Section غير موجود." });
            if (role != UserRole.Ta || section.TaId != userId) return Forbid();
            courseLabel = $"{section.Course?.Code} — {section.Course?.NameAr} · Section {section.Id}";
        }

        var rows = _db.Attendance
            .Where(a => a.Kind == kind && a.RefId == refId && a.SessionDate.Date == date)
            .ToList();

        if (rows.Count == 0)
            return Ok(new { ok = true, removed = 0, kind, sessionDate = date.ToString("yyyy-MM-dd"), scope = courseLabel });

        var students = rows.Select(r => r.StudentId).Distinct().Count();
        foreach (var row in rows) _db.Attendance.Remove(row);

        // سطر ملخّص مقروء في سجل الداتا، فوق سطور الحذف التلقائية لكل سطر.
        _db.Data.Add(new DataLogEntry
        {
            EventAt = DateTime.UtcNow,
            TableName = "Attendance",
            RecordId = refId,
            Action = "Delete",
            ActorUserId = userId,
            ActorRole = role.ToString(),
            Note = $"تراجع عن تسجيل الحضور — {kind} {refId} بتاريخ {date:yyyy-MM-dd} · {rows.Count} سطر · {students} طالب"
        });

        await _db.SaveChangesAsync();

        return Ok(new
        {
            ok = true,
            removed = rows.Count,
            students,
            kind,
            sessionDate = date.ToString("yyyy-MM-dd"),
            scope = courseLabel
        });
    }

    private static double Percent(int absences, int sessions)
    {
        if (sessions <= 0) return 100d;
        var attended = Math.Max(0, sessions - absences);
        return Math.Round(attended * 100d / sessions, 1);
    }
}

public class RecordAttendanceRequest
{
    public int EnrollmentId { get; set; }
    public string Kind { get; set; } = "Section";
    public DateTime SessionDate { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = "Absent";
}

public class BulkAttendanceRequest
{
    public string Kind { get; set; } = "Lecture";
    public List<BulkAttendanceItem> Items { get; set; } = new();
}

public class BulkAttendanceItem
{
    public int EnrollmentId { get; set; }
    public string Status { get; set; } = "Present";
    public DateTime SessionDate { get; set; } = DateTime.UtcNow;
}

public class UndoAttendanceRequest
{
    /// <summary>Lecture أو Section.</summary>
    public string Kind { get; set; } = "Lecture";
    /// <summary>معرّف المحاضرة في حالة Lecture، أو السكشن في حالة Section.</summary>
    public int RefId { get; set; }
    public DateTime SessionDate { get; set; } = DateTime.UtcNow;
}
