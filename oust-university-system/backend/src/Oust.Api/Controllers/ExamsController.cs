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

    /// <summary>أقصى سعة مسموحة لأي قاعة — الحد لمصلحة منع الغش، ومينفعش أي قاعة تعدّيه.</summary>
    public const int MaxRoomCapacity = 100;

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
            .Select(e =>
            {
                var dto = ToDto(e);
                dto.seats = Seating(e).Select(g => new ExamSeatDto
                {
                    room = g.Room,
                    capacity = g.Capacity,
                    count = g.Students.Count,
                    fromCode = g.Students.Count > 0 ? g.Students[0].Code : string.Empty,
                    toCode = g.Students.Count > 0 ? g.Students[^1].Code : string.Empty
                }).ToList();
                return dto;
            })
            .OrderBy(e => e.date).ThenBy(e => e.startTime)
            .ToList();

        return Ok(new { exams = rows, count = rows.Count });
    }

    /// <summary>
    /// قاعات الامتحانات: كل قاعة بسعتها، ومفلترة بالكلية لو اتبعتت.
    /// أول مرة بتتزرع من قاعات الجدول: الكلية = الكلية اللي بتستخدم القاعة أكتر،
    /// والسعة = أكبر مجموعة فعلية اتسجلت في القاعة (بحد أدنى 50 لقاعات السكاشن).
    /// </summary>
    [HttpGet("rooms")]
    public IActionResult Rooms([FromQuery] int? facultyId, [FromQuery] string? date,
        [FromQuery] string? start, [FromQuery] string? end)
    {
        EnsureRoomsSeeded();

        var all = _db.Rooms.OrderBy(r => r.Name).ToList();

        var filtered = false;
        var busy = new List<string>();
        if (!string.IsNullOrWhiteSpace(date) && !string.IsNullOrWhiteSpace(start) && !string.IsNullOrWhiteSpace(end)
            && DateTime.TryParseExact((date ?? "").Trim(), new[] { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd" },
                   CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            && TimeSpan.TryParse(start, out var s1) && TimeSpan.TryParse(end, out var e1) && e1 > s1)
        {
            filtered = true;
            foreach (var other in _db.Exams.Where(x => x.ExamDate.Date == day.Date).ToList())
            {
                var os = TimeSpan.TryParse(other.StartTime, out var osv) ? osv : TimeSpan.Zero;
                var oe = TimeSpan.TryParse(other.EndTime, out var oev) ? oev : TimeSpan.Zero;
                if (s1 < oe && os < e1) busy.AddRange(SplitRooms(other.Room));
            }
            busy = busy.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(r => r).ToList();
        }

        var scoped = facultyId.HasValue ? all.Where(r => r.FacultyId == facultyId.Value).ToList() : all;
        var free = filtered ? scoped.Where(r => !busy.Contains(r.Name, StringComparer.OrdinalIgnoreCase)).ToList() : scoped;

        return Ok(new
        {
            rooms = free.Select(r => new { name = r.Name, capacity = r.Capacity, facultyId = r.FacultyId }).ToList(),
            count = free.Count,
            total = all.Count,
            filtered,
            busy
        });
    }

    /// <summary>توزيع الجلوس: قاعة + سعتها + الطلبة اللي فيها بكودهم.</summary>
    private sealed record SeatGroup(string Room, int Capacity, List<(int Id, string Code)> Students);

    /// <summary>طلبة المقرر مرتبين بكودهم (CS-1-0001 ثم CS-1-0002 ...).</summary>
    private List<(int Id, string Code)> OrderedStudents(int courseId)
    {
        var ids = _db.Sections.Where(s => s.CourseId == courseId)
            .SelectMany(s => s.Enrollments).Select(e => e.StudentId).Distinct().ToList();
        return _db.Users.Where(u => ids.Contains(u.Id))
            .OrderBy(u => u.Username, StringComparer.Ordinal)
            .Select(u => new { u.Id, u.Username }).ToList()
            .Select(u => (u.Id, u.Username)).ToList();
    }

    /// <summary>
    /// الجلوس بالتوزيع: الطلبة بالترتيب على القاعات بالترتيب، كل قاعة لحد ما تمتلي.
    /// قاعة 100 طالب بتاخد أول 100، واللي بعدهم بيروحوا القاعة اللي بعدها.
    /// </summary>
    private List<SeatGroup> Seating(Exam exam)
    {
        var rooms = SplitRooms(exam.Room);
        if (rooms.Count == 0) return new List<SeatGroup>();
        var ordered = OrderedStudents(exam.CourseId);
        var caps = rooms.Select(rn => _db.Rooms.FirstOrDefault(r => r.Name == rn)?.Capacity ?? 50).ToList();
        var groups = new List<SeatGroup>();
        var index = 0;
        for (var i = 0; i < rooms.Count && index < ordered.Count; i++)
        {
            var take = Math.Min(caps[i], ordered.Count - index);
            groups.Add(new SeatGroup(rooms[i], caps[i], ordered.GetRange(index, take)));
            index += take;
        }
        return groups;
    }

    /// <summary>الامتحان ممكن يتحجز في أكتر من قاعة (فرقة 450 طالب = 9 قاعات على 50).</summary>
    private static List<string> SplitRooms(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return new List<string>();
        return raw.Split(new[] { ',', '،' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(r => r.Trim())
            .Where(r => r.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>زرع قاعات النظام مرة واحدة من بيانات الجدول (اسم + كلية + سعة).</summary>
    private void EnsureRoomsSeeded()
    {
        if (_db.Rooms.Any())
        {
            // أي قاعة اتزرعت قبل الحد ده بتتظبط عليه.
            var over = _db.Rooms.Where(r => r.Capacity > MaxRoomCapacity).ToList();
            if (over.Count > 0)
            {
                foreach (var room in over) { room.Capacity = MaxRoomCapacity; _db.Rooms.Update(room); }
                _db.SaveChanges();
            }
            return;
        }

        var courseFaculty = _db.Courses.ToDictionary(c => c.Id, c => (int?)c.FacultyId);
        var usage = new Dictionary<string, Dictionary<int, int>>(StringComparer.OrdinalIgnoreCase);
        var size = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        void Note(string room, int? fac, int students)
        {
            if (string.IsNullOrWhiteSpace(room)) return;
            var key = room.Trim();
            if (!usage.TryGetValue(key, out var map)) usage[key] = map = new Dictionary<int, int>();
            if (fac.HasValue) map[fac.Value] = map.TryGetValue(fac.Value, out var n) ? n + 1 : 1;
            size[key] = Math.Max(size.TryGetValue(key, out var s) ? s : 0, students);
        }

        foreach (var lecture in _db.Lectures.ToList())
        {
            var count = lecture.Sections.SelectMany(sec => sec.Enrollments).Select(e => e.StudentId).Distinct().Count();
            usage.TryAdd(lecture.Room?.Trim() ?? string.Empty, new Dictionary<int, int>());
            if (!string.IsNullOrWhiteSpace(lecture.Room))
                Note(lecture.Room, courseFaculty.TryGetValue(lecture.CourseId, out var f) ? f : null, count);
        }
        foreach (var section in _db.Sections.ToList())
        {
            var count = section.Enrollments.Select(e => e.StudentId).Distinct().Count();
            if (!string.IsNullOrWhiteSpace(section.Room))
                Note(section.Room, courseFaculty.TryGetValue(section.CourseId, out var f) ? f : null, count);
        }

        foreach (var pair in usage.Where(p => p.Key.Length > 0))
        {
            var dominant = pair.Value.Count > 0 ? pair.Value.OrderByDescending(x => x.Value).First().Key : (int?)null;
            var observed = size.TryGetValue(pair.Key, out var sz) ? sz : 0;
            _db.Rooms.Add(new Room
            {
                Name = pair.Key,
                FacultyId = dominant,
                Capacity = Math.Min(MaxRoomCapacity, Math.Max(50, observed))
            });
        }

        if (_db.Rooms.Any()) _db.SaveChanges();
    }

    /// <summary>إضافة امتحان — بيتحقق من تعارض الفرقة وتعارض القاعة قبل الحفظ.</summary>
    /// <summary>
    /// حاسبة السعة: لفرقة معيّنة — عدد الطلبة، وعدد القاعات المطلوبة على 50 وعلى 100،
    /// وعدد القاعات الفاضية فعلًا في الفترة المختارة.
    /// </summary>
    [HttpGet("capacity")]
    [Authorize(Roles = "Admin")]
    public IActionResult Capacity([FromQuery] int facultyId, [FromQuery] int level,
        [FromQuery] string? date, [FromQuery] string? start, [FromQuery] string? end)
    {
        var courses = _db.Courses.Where(c => c.FacultyId == facultyId && c.LevelNumber == level).Select(c => c.Id).ToList();
        var students = _db.Sections.Where(sec => courses.Contains(sec.CourseId))
            .SelectMany(sec => sec.Enrollments).Select(e => e.StudentId).Distinct().Count();

        EnsureRoomsSeeded();
        var facultyRooms = _db.Rooms.Where(r => r.FacultyId == facultyId).ToList();

        var roomsAt50 = (int)Math.Ceiling(students / 50.0);
        var roomsAt100 = (int)Math.Ceiling(students / 100.0);

        var free = facultyRooms.Count;
        var filtered = false;
        if (!string.IsNullOrWhiteSpace(date) && !string.IsNullOrWhiteSpace(start) && !string.IsNullOrWhiteSpace(end)
            && DateTime.TryParseExact((date ?? "").Trim(), new[] { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd" },
                   CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            && TimeSpan.TryParse(start, out var s1) && TimeSpan.TryParse(end, out var e1) && e1 > s1)
        {
            filtered = true;
            var busy = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var other in _db.Exams.Where(x => x.ExamDate.Date == day.Date).ToList())
            {
                var os = TimeSpan.TryParse(other.StartTime, out var osv) ? osv : TimeSpan.Zero;
                var oe = TimeSpan.TryParse(other.EndTime, out var oev) ? oev : TimeSpan.Zero;
                if (s1 < oe && os < e1) foreach (var rn in SplitRooms(other.Room)) busy.Add(rn);
            }
            free = facultyRooms.Count(r => !busy.Contains(r.Name));
        }

        return Ok(new
        {
            facultyId, level, students, roomsAt50, roomsAt100,
            roomsFree = free, roomsTotal = facultyRooms.Count, filtered, maxCapacity = MaxRoomCapacity
        });
    }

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
            Room = parsed.Value.Rooms
        };

        _db.Exams.Add(exam);
        _db.SaveChanges();
        return Ok(new { ok = true, id = exam.Id, exam = ToDto(exam) });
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

        // جدول الامتحانات بيتحدد بالتسجيل مش بفرقة الطالب: الطالب بيشوف امتحانات المقررات
        // اللي هو مسجّل فيها بس — حتى لو المقرر بتاع فرقة تانية — وعمره ما بيشوف كلية تانية.
        var exams = _db.Exams
            .Where(e => e.FacultyId == facultyId && courseIds.Contains(e.CourseId))
            .OrderBy(e => e.ExamDate)
            .ToList();

        var today = DateTime.UtcNow.Date;
        var dtos = exams.Select(e =>
        {
            var dto = ToDto(e);
            dto.daysRemaining = (int)(e.ExamDate.Date - today).TotalDays;
            // القاعة اللي الطالب بيتجلس فيها بالتوزيع بالكود، مش كل قاعات الامتحان.
            var seat = Seating(e).FirstOrDefault(g => g.Students.Any(x => x.Id == studentId));
            if (seat != null) dto.room = seat.Room;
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

    private (ExamType Type, DateTime Date, string Start, string End, string Rooms)? Validate(ExamInput input, out string error, out object? clash)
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

        // عدد الطلبة في نطاق الامتحان (المقرر في الكلية والفرقة دي) — بتقارن بسعة القاعة.
        var scopeStudents = _db.Sections.Where(sec => sec.CourseId == course.Id)
            .SelectMany(sec => sec.Enrollments).Select(e => e.StudentId).Distinct().Count();
        if (course.FacultyId != input.FacultyId || course.LevelNumber != input.Level)
        {
            error = "المقرر مش تابع للكلية والفرقة المختارين.";
            return null;
        }

        var roomNames = SplitRooms(input.Room);
        if (input.Rooms != null && input.Rooms.Count > 0)
            roomNames = SplitRooms(string.Join(",", input.Rooms.Where(r => !string.IsNullOrWhiteSpace(r))));
        if (roomNames.Count == 0) { error = "القاعة مطلوبة."; return null; }
        EnsureRoomsSeeded();
        var totalCapacity = 0;
        foreach (var roomName in roomNames)
        {
            var room = _db.Rooms.FirstOrDefault(r => r.Name == roomName);
            if (room == null)
            {
                error = "القاعة " + roomName + " مش موجودة في قاعات النظام.";
                return null;
            }
            if (room.FacultyId.HasValue && room.FacultyId.Value != input.FacultyId)
            {
                var facName = _db.Faculties.FirstOrDefault(f => f.Id == room.FacultyId.Value)?.NameAr ?? ("كلية " + room.FacultyId);
                error = "القاعة " + roomName + " تابعة لـ" + facName + ".";
                return null;
            }
            if (room.Capacity > MaxRoomCapacity)
            {
                error = "سعة القاعة " + roomName + " هي " + room.Capacity + " طالب، والحد الأقصى للقاعة " +
                        MaxRoomCapacity + " طالب. اختار قاعة تانية.";
                return null;
            }
            totalCapacity += room.Capacity;
        }
        if (scopeStudents > totalCapacity)
        {
            // الرسالة بتقول الحساب كامل: مجموع سعات القاعات المختارة، وعدد طلبة المقرر، والناقص، والحل.
            var left = scopeStudents - totalCapacity;
            var roomsPart = roomNames.Count == 1
                ? "القاعة المختارة " + roomNames[0] + " تشيل " + totalCapacity + " طالب"
                : "القاعات المختارة (" + roomNames.Count + (roomNames.Count >= 3 && roomNames.Count <= 10 ? " قاعات" : " قاعة") +
                  ") تشيل " + totalCapacity + " طالب مجموع سعاتها";
            error = roomsPart + "، ومقرر " + course.Code + " فيه " + scopeStudents + " طالب — ناقص " + left +
                    " طالب. زوّد قاعات، أو اختار قاعات سعتها " + MaxRoomCapacity + ".";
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

            var otherRooms = SplitRooms(other.Room);
            var taken = roomNames.FirstOrDefault(rn => otherRooms.Contains(rn, StringComparer.OrdinalIgnoreCase));
            if (taken != null)
            {
                var oc = _db.Courses.FirstOrDefault(c => c.Id == other.CourseId);
                error = $"القاعة {taken} محجوزة في نفس الوقت لـ{oc?.Code} ({other.StartTime}-{other.EndTime}).";
                clash = new { kind = "room", examId = other.Id, courseCode = oc?.Code, startTime = other.StartTime, endTime = other.EndTime };
                return null;
            }
        }

        return (type, date.Date, s.ToString(@"hh\:mm"), e2.ToString(@"hh\:mm"), string.Join(", ", roomNames));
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
    public List<string>? Rooms { get; set; }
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
    public List<ExamSeatDto>? seats { get; set; }
}

public class ExamSeatDto
{
    public string room { get; set; } = string.Empty;
    public int capacity { get; set; }
    public int count { get; set; }
    public string fromCode { get; set; } = string.Empty;
    public string toCode { get; set; } = string.Empty;
}
