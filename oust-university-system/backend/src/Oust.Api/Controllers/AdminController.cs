using Microsoft.AspNetCore.Authorization;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Oust.Api.Data;
using Oust.Api.Data.Excel;
using Oust.Api.DataStructures;
using Oust.Api.Dtos;
using Oust.Api.Models;
using Oust.Api.Services;

namespace Oust.Api.Controllers;

/// <summary>
/// كل ما يخص إدارة الحسابات والهيكل — للإدارة فقط (Admin).
/// حذف الحسابات نهائيًا مقصور على هذا الـcontroller.
/// </summary>
[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private const string CurrentSemester = "خريف 2026";
    private readonly ExcelDataContext _db;
    private readonly PasswordService _passwords;
    private readonly SessionDirectory _sessions;
    private readonly SectionWaitingList _waitingList;
    private readonly ChatHistoryCache _chatCache;

    public AdminController(ExcelDataContext db, PasswordService passwords, SessionDirectory sessions, SectionWaitingList waitingList, ChatHistoryCache chatCache)
    {
        _db = db;
        _passwords = passwords;
        _sessions = sessions;
        _waitingList = waitingList;
        _chatCache = chatCache;
    }

    [HttpGet("overview")]
    public async Task<ActionResult<OverviewDto>> Overview() => Ok(new OverviewDto
    {
        Faculties = await _db.Faculties.CountAsync(),
        Levels = await _db.Levels.CountAsync(),
        Students = await _db.Users.CountAsync(u => u.Role == UserRole.Student),
        Staff = await _db.Users.CountAsync(u => u.Role == UserRole.Doctor || u.Role == UserRole.Ta),
        Courses = await _db.Courses.CountAsync(),
        CoursesWithEnrollments = await _db.Enrollments.Select(e => e.CourseId).Distinct().CountAsync(),
        Sections = await _db.Sections.CountAsync(),
        Enrollments = await _db.Enrollments.CountAsync(),
        Rooms = await _db.ChatRooms.CountAsync(),
        Messages = await _db.ChatMessages.CountAsync()
    });

    [HttpGet("users")]
    public async Task<ActionResult<PagedUsersDto>> Users(
        [FromQuery] string q,
        [FromQuery] int? facultyId,
        [FromQuery] int? levelId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 200) pageSize = 25;

        var query = _db.Users
            
            
            .Where(u => u.Role == UserRole.Student || u.Role == UserRole.Doctor || u.Role == UserRole.Ta);

        if (!string.IsNullOrWhiteSpace(q))
        {
            // بحث مطبّع: بيتجاهل التشكيل واختلاف الألف/التاء المربوطة/الياء،
            // وبيقبل أكتر من كلمة بأي ترتيب (اسم + رقم جامعي في نفس الخانة).
            var term = q.Trim();
            var raw = query.ToList();
            var matches = raw.Where(u => ArabicSearch.Matches(u.Username, term) || ArabicSearch.Matches(u.FullName, term)
                                         || ArabicSearch.Matches(u.Email, term)).ToList();
            query = matches.AsQueryable();
        }
        if (facultyId.HasValue) query = query.Where(u => u.FacultyId == facultyId.Value);
        if (levelId.HasValue) query = query.Where(u => u.LevelId == levelId.Value);

        var total = await query.CountAsync();
        var gpaIndex = GpaIndex.Build(_db, CurrentSemester);
        var rows = await query
            .OrderBy(u => u.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new UserRowDto
            {
                Id = u.Id,
                Code = u.Username,
                FullName = u.FullName,
                Role = u.Role.ToString(),
                FacultyId = u.FacultyId,
                FacultyName = u.Faculty != null ? u.Faculty.NameAr : string.Empty,
                LevelId = u.LevelId,
                LevelNumber = u.Level != null ? u.Level.Number : (int?)null,
                Active = u.IsActive,
                Gpa = u.Gpa
            })
            .ToListAsync();

        // المعدل المعروض هو المحسوب من الدرجات، مش العمود المخزّن.
        foreach (var row in rows)
            if (gpaIndex.TryGetValue(row.Id, out var computed)) row.Gpa = (double)computed;

        return Ok(new PagedUsersDto { Total = total, Page = page, PageSize = pageSize, Rows = rows });
    }

    [HttpPost("users")]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
    {
        if (request == null) return BadRequest(new { message = "طلب غير صالح." });

        // التحقق من المدخلات قبل أي كتابة: الاسم، الدور، الكلية، الفرقة، الكود.
        var nameProblem = DataValidation.NameProblem(request.FullName);
        if (nameProblem != null) return BadRequest(new { message = nameProblem });

        if (!Enum.TryParse<UserRole>(request.Role ?? "Student", true, out var role) || role == UserRole.Admin)
            return BadRequest(new { message = "الدور غير صالح." });

        var faculty = await _db.Faculties.FirstOrDefaultAsync(f => f.Id == request.FacultyId);
        if (faculty == null) return BadRequest(new { message = "الكلية مطلوبة." });

        Level level = null;
        if (role == UserRole.Student)
        {
            if (!request.LevelId.HasValue) return BadRequest(new { message = "الفرقة مطلوبة للطالب." });
            level = await _db.Levels.FirstOrDefaultAsync(l => l.Id == request.LevelId.Value && l.FacultyId == faculty.Id);
            if (level == null) return BadRequest(new { message = "الفرقة لا تتبع هذه الكلية." });
        }

        var username = (request.Code ?? string.Empty).Trim();
        if (username.Length == 0)
        {
            // الكود بيتولّد بنمط الدور نفسه: طالب CS-1-0001، دكتور DR-CS-01، معيد TA-CS-01.
            username = NextCode(role, faculty.Code, level?.Number);
        }
        else
        {
            var codeProblem = DataValidation.CodeProblem(username, role);
            if (codeProblem != null) return BadRequest(new { message = codeProblem });
            if (await _db.Users.AnyAsync(u => u.Username == username))
                return BadRequest(new { message = "الكود مستخدم بالفعل." });
        }

        var email = username.ToLowerInvariant() + "@oust.edu.eg";
        var emailProblem = DataValidation.EmailProblem(email);
        if (emailProblem != null) return BadRequest(new { message = emailProblem });

        // الحساب الجديد بياخد نفس هاش كلمة المرور الموحّدة من حساب موجود بنفس الدور،
        // فمفيش أي كلمة مرور نصية في الكود ولا في الطلب.
        var passwordHash = await SharedPasswordHashAsync(role);

        var user = new AppUser
        {
            Username = username,
            FullName = request.FullName.Trim(),
            Email = email,
            PasswordHash = passwordHash,
            Role = role,
            FacultyId = faculty.Id,
            LevelId = role == UserRole.Student ? level.Id : (int?)null,
            MustChangePassword = false,
            IsActive = true
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return Ok(new { id = user.Id, code = user.Username, fullName = user.FullName, role = user.Role.ToString() });
    }

    /// <summary>
    /// كود جديد فريد لنفس الدور: بيعدّ الموجود بنفس البادئة ويزوّد، وبيتحقق من عدم التكرار
    /// في كل المستخدمين (مش الطلاب بس) — ده اللي كان بيخلي الدكتور والمعيد يتعملوا بكود طالب.
    /// </summary>
    private string NextCode(UserRole role, string facultyCode, int? levelNumber)
    {
        var prefix = role switch
        {
            UserRole.Student => $"{facultyCode}-{levelNumber ?? 1}-",
            UserRole.Doctor => $"DR-{facultyCode}-",
            UserRole.Ta => $"TA-{facultyCode}-",
            _ => facultyCode + "-"
        };

        var existing = _db.Users.Where(u => u.Username.StartsWith(prefix)).Select(u => u.Username).ToList();
        var next = existing.Count + 1;
        var taken = _db.Users.Select(u => u.Username).ToHashSet(StringComparer.OrdinalIgnoreCase);

        string candidate;
        do
        {
            candidate = prefix + (role == UserRole.Student ? next.ToString("0000") : next.ToString("00"));
            next++;
        } while (taken.Contains(candidate));

        return candidate;
    }

    /// <summary>تغيير اسم مستخدم موجود (دكتور/معيد/طالب) — الـid بيفضل زي ما هو فكل الإسنادات تفضل صحيحة.</summary>
    /// <summary>
    /// إعادة توزيع أيام ومواعيد السكاشن على الأسبوع (الأحد..الخميس) من غير ما نلمس أي سكشن أو تسجيل:
    /// الـId بيفضل زي ما هو، فالحضور والدرجات والتسجيلات كلها فاضلة على نفس السكشن.
    /// الشروط: مفيش قاعة محجوزة مرتين في نفس الوقت، ومفيش طالب عنده سكشنين أو سكشن ومحاضرة في نفس الوقت.
    /// </summary>
    /// <summary>
    /// إعادة تقسيم السكاشن على قاعدة المستخدم: ≤30 طالب لكل سكشن (المستهدف 25-28)،
    /// مع توزيع الأيام والقاعات وتوزيع المعيدين. استدعِه بـ apply=false الأول لمراجعة الأرقام.
    /// </summary>
    /// <summary>
    /// إعادة توزيع يوم وساعة السكاشن على شبكة 5 أيام × 8 فترات بحيث مفيش تعارض طلبة ولا معيدين ولا قاعات،
    /// ومن غير أي تغيير في التسجيلات أو المعيدين أو القاعات أو الدرجات. apply=false بيقيس بس.
    /// </summary>
    [HttpPost("sections/recolor")]
    public IActionResult RecolorSections([FromQuery] bool apply = false)
    {
        var result = TimetableRecolorer.Recolor(_db, apply);
        return Ok(new { result, saveError = _db.LastSaveError });
    }

    [HttpPost("sections/regenerate")]
    public IActionResult RegenerateSections([FromQuery] bool apply = false)
    {
        var before = GC.GetTotalMemory(forceFullCollection: true);
        var result = SectionPlanner.Regenerate(_db, apply);
        var after = GC.GetTotalMemory(forceFullCollection: true);
        return Ok(new
        {
            result,
            memory = new
            {
                beforeMb = Math.Round(before / 1024d / 1024d, 1),
                afterMb = Math.Round(after / 1024d / 1024d, 1)
            },
            saveError = _db.LastSaveError,
            lastSavedAt = _db.LastSavedAt
        });
    }

    /// <summary>حذف رسالة شات واحدة — للإدارة فقط، وبيمسحها من الكاش كمان عشان تختفي فورًا.</summary>
    [HttpDelete("chat/messages/{id:int}")]
    public async Task<IActionResult> DeleteChatMessage(int id)
    {
        var message = await _db.ChatMessages.FirstOrDefaultAsync(m => m.Id == id);
        if (message == null) return NotFound(new { message = "الرسالة غير موجودة." });

        var roomId = message.RoomId;
        var body = message.Body;
        _db.ChatMessages.Remove(message);
        await _db.SaveChangesAsync();
        _chatCache.Invalidate(roomId);

        return Ok(new { ok = true, deletedId = id, roomId, body });
    }

    [HttpPost("sections/redistribute-days")]
    public async Task<IActionResult> RedistributeSectionDays()
    {
        var days = new[] { "الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس" };
        var slots = new[]
        {
            ("08:00", "09:30"), ("09:30", "11:00"), ("11:00", "12:30"),
            ("12:30", "14:00"), ("14:00", "15:30"), ("15:30", "17:00")
        };

        var sections = _db.Sections.Items.ToList();
        var computersFacultyId = _db.Faculties.Items
            .Where(f => string.Equals(f.Code, "CS", StringComparison.OrdinalIgnoreCase))
            .Select(f => (int?)f.Id)
            .FirstOrDefault();

        var lectures = _db.Lectures.Items.ToDictionary(l => l.Id);
        var studentsBySection = _db.Enrollments.Items
            .GroupBy(e => e.SectionId)
            .ToDictionary(g => g.Key, g => g.Select(e => e.StudentId).Distinct().ToList());

        var hallPool = new List<string>();
        foreach (var building in new[] { "C1", "C2", "C3" })
            for (var n = 1; n <= 20; n++)
                hallPool.Add($"{building}-3{n:00}");

        var before = sections.GroupBy(s => s.Day).ToDictionary(g => g.Key, g => g.Count());

        var roomBusy = new HashSet<string>();
        var studentBusy = new HashSet<string>();
        foreach (var lecture in lectures.Values)
            roomBusy.Add($"{lecture.Room}|{lecture.Day}|{lecture.StartTime}");

        // مدرجات كلية الحاسبات: نفس القاعدة، دور ثالث مخصص للمدرجات، وكل مدرج بيتلف عليه بالدور.
        var hallRotation = 0;
        if (computersFacultyId.HasValue)
        {
            foreach (var lecture in lectures.Values.OrderBy(l => l.Id))
            {
                var course = _db.Courses.Items.FirstOrDefault(c => c.Id == lecture.CourseId);
                if (course == null || course.FacultyId != computersFacultyId.Value) continue;
                for (var offset = 0; offset < hallPool.Count; offset++)
                {
                    var index = (hallRotation + offset) % hallPool.Count;
                    var candidate = hallPool[index];
                    if (roomBusy.Contains($"{candidate}|{lecture.Day}|{lecture.StartTime}")) continue;
                    roomBusy.Remove($"{lecture.Room}|{lecture.Day}|{lecture.StartTime}");
                    lecture.Room = candidate;
                    hallRotation = index + 1;
                    break;
                }
                roomBusy.Add($"{lecture.Room}|{lecture.Day}|{lecture.StartTime}");
            }
        }

        foreach (var section in sections)
        {
            if (lectures.TryGetValue(section.LectureId, out var lecture)
                && studentsBySection.TryGetValue(section.Id, out var students))
            {
                foreach (var studentId in students)
                    studentBusy.Add($"{studentId}|{lecture.Day}|{lecture.StartTime}");
            }
        }

        // غرف كلية الحاسبات (FacultyId = 2): الأكواد الحقيقية من جدول المستوى الثاني
        // اللي المستخدم بعته (Level 2 Schedule)، وبعدها أكواد مولّدة بنفس القاعدة
        // C{building}-{floor}{room}. الحرف B معناه «بدروم» وبيفضل حرف زي ما هو (C2-B05).
        var realRooms = new[]
        {
            "C2-002", "C2-004", "C2-005", "C2-006", "C2-101", "C2-102", "C2-103", "C2-104",
            "C2-105", "C2-204", "C2-205", "C2-B05", "C3-001", "C3-008", "C3-101", "C3-106",
            "C3-108", "C3-201", "C3-206"
        };
        var sectionRoomPool = new List<string>(realRooms);
        foreach (var building in new[] { "C1", "C2", "C3" })
            foreach (var floor in new[] { "0", "1", "2" })
                for (var n = 1; n <= 12; n++)
                    sectionRoomPool.Add($"{building}-{floor}{n:00}");

        var rotation = 0;
        var roomRotation = 0;
        var unplaced = 0;
        foreach (var section in sections.OrderBy(s => s.CourseId).ThenBy(s => s.Id))
        {
            var students = studentsBySection.TryGetValue(section.Id, out var list) ? list : new List<int>();
            var placed = false;

            for (var attempt = 0; attempt < days.Length * slots.Length; attempt++)
            {
                var index = (rotation + attempt) % (days.Length * slots.Length);
                var day = days[index / slots.Length];
                var slot = slots[index % slots.Length];
                if (roomBusy.Contains($"{section.Room}|{day}|{slot.Item1}")) continue;
                if (students.Any(id => studentBusy.Contains($"{id}|{day}|{slot.Item1}"))) continue;

                section.Day = day;
                section.StartTime = slot.Item1;
                section.EndTime = slot.Item2;
                rotation = index + 1;
                placed = true;
                break;
            }

            if (!placed) { unplaced++; continue; }

            // غرف كلية الحاسبات: كود من المجموعة الحقيقية الأول، وبعدها المولّد، بشرط تكون فاضية في نفس الوقت.
            // بنلف على المجموعة (مش بناخد أول واحدة فاضية) عشان الطالب ميقعدش في نفس القاعة طول الأسبوع.
            if (computersFacultyId.HasValue && section.Course?.FacultyId == computersFacultyId.Value)
            {
                for (var offset = 0; offset < sectionRoomPool.Count; offset++)
                {
                    var index = (roomRotation + offset) % sectionRoomPool.Count;
                    var candidate = sectionRoomPool[index];
                    if (roomBusy.Contains($"{candidate}|{section.Day}|{section.StartTime}")) continue;
                    section.Room = candidate;
                    roomRotation = index + 1;
                    break;
                }
            }

            roomBusy.Add($"{section.Room}|{section.Day}|{section.StartTime}");
            foreach (var studentId in students)
                studentBusy.Add($"{studentId}|{section.Day}|{section.StartTime}");
        }

        await _db.SaveChangesAsync();

        var after = _db.Sections.Items.GroupBy(s => s.Day).ToDictionary(g => g.Key, g => g.Count());
        return Ok(new
        {
            sections = sections.Count,
            unplaced,
            before = days.Select(d => new { day = d, count = before.TryGetValue(d, out var c) ? c : 0 }),
            after = days.Select(d => new { day = d, count = after.TryGetValue(d, out var c) ? c : 0 })
        });
    }

    /// <summary>تحديث اسم ووصف المقررات دفعة واحدة (بالإنجليزية) — مطابقة بالكود.</summary>
    [HttpPost("courses/content")]
    public async Task<IActionResult> UpdateCourseContent([FromBody] CourseContentRequest request)
    {
        if (request?.Items == null || request.Items.Count == 0)
            return BadRequest(new { message = "لا توجد مقررات في الطلب." });

        var courses = await _db.Courses.ToListAsync();
        var byCode = courses.ToDictionary(c => c.Code.Trim().ToUpperInvariant(), c => c);
        var updated = new List<object>();
        var missing = new List<string>();

        foreach (var item in request.Items)
        {
            var key = (item.Code ?? string.Empty).Trim().ToUpperInvariant();
            if (!byCode.TryGetValue(key, out var course)) { missing.Add(item.Code ?? "?"); continue; }
            if (!string.IsNullOrWhiteSpace(item.Name)) course.NameAr = item.Name.Trim();
            if (!string.IsNullOrWhiteSpace(item.Description)) course.Description = item.Description.Trim();
            updated.Add(new { code = course.Code, name = course.NameAr });
        }

        await _db.SaveChangesAsync();
        return Ok(new { updated = updated.Count, missing, courses = updated });
    }

    [HttpPost("users/{id:int}/name")]
    public async Task<IActionResult> RenameUser(int id, [FromBody] RenameUserRequest request)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return NotFound(new { message = "المستخدم غير موجود." });
        if (user.Role == UserRole.Admin) return BadRequest(new { message = "لا يمكن تعديل حساب الإدارة." });

        var problem = DataValidation.NameProblem(request?.FullName);
        if (problem != null) return BadRequest(new { message = problem });

        user.FullName = request!.FullName.Trim();
        await _db.SaveChangesAsync();
        return Ok(new { id = user.Id, code = user.Username, fullName = user.FullName });
    }

    /// <summary>إسناد محاضرة لدكتور في نفس الكلية.</summary>
    [HttpPost("lectures/{id:int}/doctor")]
    public async Task<IActionResult> AssignLectureDoctor(int id, [FromBody] AssignStaffRequest request)
    {
        var lecture = await _db.Lectures.FirstOrDefaultAsync(l => l.Id == id);
        if (lecture == null) return NotFound(new { message = "المحاضرة غير موجودة." });
        var doctor = await _db.Users.FirstOrDefaultAsync(u => u.Id == request.StaffId && u.Role == UserRole.Doctor);
        if (doctor == null) return BadRequest(new { message = "الدكتور غير موجود." });

        var course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == lecture.CourseId);
        if (course != null && doctor.FacultyId != course.FacultyId)
            return BadRequest(new { message = "الدكتور من كلية مختلفة عن المقرر." });

        lecture.DoctorId = doctor.Id;
        await _db.SaveChangesAsync();
        return Ok(new { lectureId = lecture.Id, doctorId = doctor.Id, doctorName = doctor.FullName });
    }

    /// <summary>إسناد سكشن لمعيد في نفس الكلية.</summary>
    [HttpPost("sections/{id:int}/ta")]
    public async Task<IActionResult> AssignSectionTa(int id, [FromBody] AssignStaffRequest request)
    {
        var section = await _db.Sections.FirstOrDefaultAsync(s => s.Id == id);
        if (section == null) return NotFound(new { message = "Section غير موجود." });
        var ta = await _db.Users.FirstOrDefaultAsync(u => u.Id == request.StaffId && u.Role == UserRole.Ta);
        if (ta == null) return BadRequest(new { message = "المعيد غير موجود." });

        section.TaId = ta.Id;
        await _db.SaveChangesAsync();
        return Ok(new { sectionId = section.Id, taId = ta.Id, taName = ta.FullName });
    }

    [HttpDelete("users/{id:int}")]
    public async Task<IActionResult> DeleteUser(int id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return NotFound(new { message = "المستخدم غير موجود." });
        if (user.Role == UserRole.Admin)
            return BadRequest(new { message = "لا يمكن حذف حساب الإدارة." });

        if (user.Role == UserRole.Doctor || user.Role == UserRole.Ta)
        {
            var hasSections = await _db.Sections.AnyAsync(s => s.TaId == id) || await _db.Lectures.AnyAsync(l => l.DoctorId == id);
            if (hasSections)
                return BadRequest(new { message = "الدكتور أو المعيد مسند إلى Sections. يجب إعادة إسناد Sections أولًا." });
        }

        // رسائل الشات مرتبطة بالمستخدم بقيود Restrict — نمسحها الأول.
        var messages = await _db.ChatMessages.Where(m => m.SenderId == id).ToListAsync();
        if (messages.Count > 0) _db.ChatMessages.RemoveRange(messages);

        _db.Users.Remove(user);
        await _db.SaveChangesAsync();

        return Ok(new { ok = true, deletedId = id });
    }

    /// <summary>إعادة تعيين كلمة مرور فرقة كاملة (450 حساب) — الباسورد الموحّد.</summary>
    [HttpPost("levels/{id:int}/reset-password")]
    public async Task<IActionResult> ResetLevelPassword(int id, [FromBody] ResetPasswordRequest request)
    {
        var level = await _db.Levels.FirstOrDefaultAsync(l => l.Id == id);
        if (level == null) return NotFound(new { message = "الفرقة غير موجودة." });

        if (request == null || string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 8)
            return BadRequest(new { message = "يجب ألا تقل كلمة المرور الجديدة عن 8 أحرف." });

        var strength = PasswordPolicy.Check(request.NewPassword);
        if (!strength.Ok) return BadRequest(new { message = strength.Message });

        var hash = _passwords.Hash(request.NewPassword);
        var students = _db.Users.Where(u => u.Role == UserRole.Student && u.LevelId == id).ToList();
        foreach (var student in students)
        {
            student.PasswordHash = hash;
            student.MustChangePassword = true;
            _db.Users.Update(student);
        }

        await _db.SaveChangesAsync();
        return Ok(new { updated = students.Count });
    }

    // ======================================================================
    //  نقاط نهاية مبنية على البنيات المكتوبة بأيدينا (Merge Sort / Binary Search / HashTable)
    // ======================================================================

    /// <summary>الجلسات النشطة من HashTable (توكن ← مستخدم) مع معامل التحميل وعدد الـrehash.</summary>
    [HttpGet("sessions")]
    public IActionResult Sessions() => Ok(new
    {
        active = _sessions.Count,
        buckets = _sessions.BucketCount,
        loadFactor = Math.Round(_sessions.LoadFactor, 3),
        rehashCount = _sessions.RehashCount,
        sessions = _sessions.List()
    });

    /// <summary>
    /// ترتيب الطلاب بالمعدل التراكمي بـMergeSort (O(n log n)) بدل OrderBy —
    /// ده اللي بيشغّل صفحة «العميد» في لوحة الإدارة.
    /// </summary>
    [HttpGet("users/sorted-by-gpa")]
    public async Task<IActionResult> SortedByGpa([FromQuery] int take = 50, [FromQuery] int? facultyId = null)
    {
        if (take < 1 || take > 500) take = 50;
        var gpaIndex = GpaIndex.Build(_db, CurrentSemester);

        var query = _db.Users
            .Where(u => u.Role == UserRole.Student);
        if (facultyId.HasValue) query = query.Where(u => u.FacultyId == facultyId.Value);

        var students = await query.ToListAsync();
        var array = students.ToArray();
        var stats = SortAlgorithms.MergeSort(array, (a, b) =>
            (gpaIndex.TryGetValue(b.Id, out var gb) ? gb : 0m)
            .CompareTo(gpaIndex.TryGetValue(a.Id, out var ga) ? ga : 0m)); // تنازلي بالمعدل المحسوب

        return Ok(new
        {
            total = students.Count,
            returned = Math.Min(take, students.Count),
            sort = new
            {
                algorithm = stats.Algorithm,
                comparisons = stats.Comparisons,
                swaps = stats.Swaps,
                elapsedMs = Math.Round(stats.ElapsedMilliseconds, 2),
                itemCount = stats.ItemCount
            },
            rows = array.Take(take).Select(u => new UserRowDto
            {
                Id = u.Id,
                Code = u.Username,
                FullName = u.FullName,
                Role = u.Role.ToString(),
                FacultyId = u.FacultyId,
                FacultyName = u.Faculty != null ? u.Faculty.NameAr : string.Empty,
                LevelId = u.LevelId,
                LevelNumber = u.Level != null ? u.Level.Number : (int?)null,
                Active = u.IsActive,
                Gpa = gpaIndex.TryGetValue(u.Id, out var g1) ? (double)g1 : u.Gpa
            })
        });
    }

    /// <summary>
    /// بحث سريع بكود الطالب: بحث ثنائي O(log n) على الأكواد المرتّبة،
    /// مع مقارنة مباشرة بالبحث الخطي O(n) عشان الفرق يبان بالأرقام.
    /// </summary>
    [HttpGet("users/quick-search")]
    public async Task<IActionResult> QuickSearch([FromQuery] string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return BadRequest(new { message = "اكتب كود الطالب." });

        var target = code.Trim();
        var codes = await _db.Users.Where(u => u.Role == UserRole.Student)
            .Select(u => u.Username).ToListAsync();

        // الأكواد لازم تكون مرتّبة للبحث الثنائي
        codes.Sort(StringComparer.Ordinal);

        var binaryWatch = System.Diagnostics.Stopwatch.StartNew();
        var index = SearchAlgorithms.BinarySearch(codes, target, out var binaryComparisons);
        binaryWatch.Stop();

        var linearWatch = System.Diagnostics.Stopwatch.StartNew();
        var linearIndex = SearchAlgorithms.LinearSearch(codes, c => c == target, out var linearComparisons);
        linearWatch.Stop();

        UserRowDto row = null;
        if (index >= 0)
        {
            var student = await _db.Users
                .FirstOrDefaultAsync(u => u.Username == target);
            if (student != null)
            {
                row = new UserRowDto
                {
                    Id = student.Id,
                    Code = student.Username,
                    FullName = student.FullName,
                    Role = student.Role.ToString(),
                    FacultyId = student.FacultyId,
                    FacultyName = student.Faculty != null ? student.Faculty.NameAr : string.Empty,
                    LevelId = student.LevelId,
                    LevelNumber = student.Level != null ? student.Level.Number : (int?)null,
                    Active = student.IsActive,
                    Gpa = GpaIndex.Build(_db, CurrentSemester)
                        .TryGetValue(student.Id, out var computedGpa) ? (double)computedGpa : student.Gpa
                };
            }
        }

        return Ok(new
        {
            found = index >= 0,
            code = target,
            record = row,
            totalCodes = codes.Count,
            binary = new { index, comparisons = binaryComparisons, elapsedMs = Math.Round(binaryWatch.Elapsed.TotalMilliseconds, 4) },
            linear = new { index = linearIndex, comparisons = linearComparisons, elapsedMs = Math.Round(linearWatch.Elapsed.TotalMilliseconds, 4) }
        });
    }

    /// <summary>
    /// تغيير كلمة مرور حساب بكلمة حقيقية: بتتخزن PBKDF2 نهائي، ومن غير أي علامة مؤقتة.
    /// (كان أي تعديل على حساب بيرجّعه لباسورد مؤقت ويفرض تغييره.)
    /// </summary>
    /// <summary>
    /// تدوير كلمة المرور الموحّدة: بياخد الكلمة الجديدة في الطلب، ويحسب لها PBKDF2،
    /// وبيحطها لكل الحسابات ما عدا حساب الإدارة، وبيحفظ مرة واحدة.
    /// الكلمة نفسها مش بتتخزّن ولا بتتطبع في أي مكان.
    /// </summary>
    [HttpPost("users/rotate-password")]
    public async Task<IActionResult> RotateSharedPassword([FromBody] ResetPasswordRequest request)
    {
        var password = request?.NewPassword ?? string.Empty;
        var strength = PasswordPolicy.Check(password);
        if (!strength.Ok) return BadRequest(new { message = strength.Message });

        var accounts = _db.Users.Items.Where(u => u.Role != UserRole.Admin).ToList();
        foreach (var account in accounts)
        {
            account.PasswordHash = _passwords.Hash(password);
            account.MustChangePassword = false;
            _db.Users.Update(account);
        }

        await _db.SaveChangesAsync();
        _db.Flush();
        return Ok(new { updated = accounts.Count, adminsSkipped = _db.Users.Items.Count(u => u.Role == UserRole.Admin) });
    }

    /// <summary>
    /// تطبيق عمود PasswordHash من شيت Users في ملف Excel مرفوع: بيطابق بالـUsername
    /// وبينسخ الهاش بس. مفيش أي كلمة مرور نصية في الطلب ولا في الرد، وحساب الإدارة بيتخطى.
    /// </summary>
    [HttpPost("users/import-hashes")]
    public async Task<IActionResult> ImportPasswordHashes(IFormFile? file)
    {
        if (file == null || file.Length == 0) return BadRequest(new { message = "الملف مطلوب." });

        var rows = new List<(string Username, string Hash)>();
        using (var buffer = new MemoryStream())
        {
            await file.CopyToAsync(buffer);
            buffer.Position = 0;
            using var workbook = new XLWorkbook(buffer);
            if (!workbook.Worksheets.TryGetWorksheet("Users", out var sheet))
                return BadRequest(new { message = "الشيت Users مش موجود في الملف." });

            var userCol = 0;
            var hashCol = 0;
            foreach (var cell in sheet.Row(1).CellsUsed())
            {
                var text = cell.GetString().Trim();
                if (string.Equals(text, "Username", StringComparison.OrdinalIgnoreCase)) userCol = cell.Address.ColumnNumber;
                if (string.Equals(text, "PasswordHash", StringComparison.OrdinalIgnoreCase)) hashCol = cell.Address.ColumnNumber;
            }
            if (userCol == 0 || hashCol == 0)
                return BadRequest(new { message = "لازم عمودين Username و PasswordHash." });

            foreach (var row in sheet.RowsUsed().Skip(1))
            {
                var username = row.Cell(userCol).GetString().Trim();
                var hash = row.Cell(hashCol).GetString().Trim();
                if (username.Length == 0 || !hash.StartsWith("PBKDF2$", StringComparison.Ordinal)) continue;
                rows.Add((username, hash));
            }
        }

        var applied = 0;
        var skippedAdmins = 0;
        var unknown = new List<string>();
        foreach (var (username, hash) in rows)
        {
            var user = _db.Users.Items.FirstOrDefault(u => string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase));
            if (user == null) { unknown.Add(username); continue; }
            if (user.Role == UserRole.Admin) { skippedAdmins++; continue; }
            user.PasswordHash = hash;
            user.MustChangePassword = false;
            _db.Users.Update(user);
            applied++;
        }

        await _db.SaveChangesAsync();
        _db.Flush();
        return Ok(new { applied, skippedAdmins, unknown = unknown.Count, unknownSample = unknown.Take(10).ToList() });
    }

    /// <summary>
    /// هاش كلمة المرور الموحّدة الحالية: بناخده من حساب موجود بدل ما نخزّن الكلمة نفسها في أي مكان.
    /// </summary>
    private Task<string> SharedPasswordHashAsync(UserRole? role)
    {
        var candidates = _db.Users.Items
            .Where(u => u.Role != UserRole.Admin && u.IsActive
                        && !string.IsNullOrEmpty(u.PasswordHash)
                        && u.PasswordHash.StartsWith("PBKDF2$"))
            .OrderBy(u => u.Id)
            .ToList();
        var pick = (role.HasValue ? candidates.FirstOrDefault(u => u.Role == role.Value) : null)
                   ?? candidates.FirstOrDefault();
        return Task.FromResult(pick?.PasswordHash ?? _passwords.Hash(SeedCatalog.StudentPassword));
    }

    [HttpPost("users/{id:int}/password")]
    public async Task<IActionResult> SetUserPassword(int id, [FromBody] ResetPasswordRequest request)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return NotFound(new { message = "المستخدم غير موجود." });

        var strength = PasswordPolicy.Check(request?.NewPassword);
        if (!strength.Ok) return BadRequest(new { message = strength.Message });

        user.PasswordHash = _passwords.Hash(request.NewPassword);
        user.MustChangePassword = false;
        _db.Users.Update(user);
        await _db.SaveChangesAsync();

        return Ok(new { ok = true, id = user.Id, permanent = true });
    }

    /// <summary>كتابة فورية لملف Excel (بدل انتظار الحفظ في الخلفية) — مفيدة بعد عمليات كبيرة.</summary>
    /// <summary>نسخة احتياطية من ملف البيانات على الفوليوم نفسه، بترجع الحجم والبصمة.</summary>
    /// <summary>تنزيل ملف البيانات الحالي كما هو (أدمن) — للتسليم أو للنسخ الاحتياطي خارج الخدمة.</summary>
    [HttpGet("data/export")]
    [Authorize(Roles = "Admin")]
    public IActionResult ExportData()
    {
        if (!System.IO.File.Exists(_db.FilePath)) return NotFound(new { message = "ملف البيانات مش موجود." });
        var name = Path.GetFileName(_db.FilePath);
        return PhysicalFile(_db.FilePath, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", name);
    }

    [HttpPost("data/backup")]
    [Authorize(Roles = "Admin")]
    public IActionResult Backup()
    {
        var source = _db.FilePath;
        if (!System.IO.File.Exists(source)) return NotFound(new { message = "ملف البيانات مش موجود." });
        var name = Path.GetFileNameWithoutExtension(source) + "-backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".xlsx";
        var target = Path.Combine(Path.GetDirectoryName(source) ?? ".", name);
        System.IO.File.Copy(source, target, overwrite: false);
        using var stream = System.IO.File.OpenRead(target);
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream)).ToLowerInvariant();
        return Ok(new { file = name, bytes = new FileInfo(target).Length, sha256 = hash });
    }

    /// <summary>رجوع لنسخة احتياطية: بيوقف الحفظ التلقائي وينسخ النسخة مكان الملف الحالي. محتاج إعادة تشغيل بعدها.</summary>
    [HttpPost("data/restore")]
    [Authorize(Roles = "Admin")]
    public IActionResult Restore([FromBody] BackupRestoreRequest request)
    {
        var dir = Path.GetDirectoryName(_db.FilePath) ?? ".";
        var source = Path.Combine(dir, request.File);
        if (!System.IO.File.Exists(source)) return NotFound(new { message = "النسخة الاحتياطية مش موجودة." });
        _db.AutoSavePaused = true;
        System.IO.File.Copy(source, _db.FilePath, overwrite: true);
        return Ok(new { restored = request.File, bytes = new FileInfo(_db.FilePath).Length, note = "الحفظ التلقائي متوقف؛ يلزم إعادة تشغيل الخدمة لقراءة الملف." });
    }

    /// <summary>
    /// تنزيل نسخة احتياطية بالاسم من فوليوم الخدمة — للمراجعة والمقارنة، قراءة فقط.
    /// الاسم بيتفلتر (اسم ملف بس، من غير مسارات) والملف لازم يكون موجود في نفس مجلد البيانات.
    /// </summary>
    [HttpGet("data/backup/{file}")]
    [Authorize(Roles = "Admin")]
    public IActionResult DownloadBackup(string file)
    {
        var name = Path.GetFileName(file ?? string.Empty);
        if (string.IsNullOrWhiteSpace(name) || name != file || !name.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "اسم الملف غير صالح." });

        var dir = Path.GetDirectoryName(_db.FilePath) ?? ".";
        var path = Path.Combine(dir, name);
        if (!System.IO.File.Exists(path)) return NotFound(new { message = "النسخة الاحتياطية مش موجودة." });

        return PhysicalFile(path, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", name);
    }

    /// <summary>
    /// حذف كل سطور الحضور لجلسة واحدة (محاضرة أو سكشن + تاريخ) بحفظ واحد.
    /// بديل عن حذف سطر سطر اللي بيعيد كتابة الملف مئات المرات.
    /// </summary>
    [HttpPost("attendance/session/remove")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> RemoveSessionAttendance([FromBody] SessionAttendanceRequest request)
    {
        if (request == null) return BadRequest(new { message = "طلب غير صالح." });
        var kind = (request.Kind ?? string.Empty).Trim();
        if (!string.Equals(kind, "Lecture", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(kind, "Section", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "يجب أن يكون نوع الحضور Lecture أو Section." });

        kind = string.Equals(kind, "Lecture", StringComparison.OrdinalIgnoreCase) ? "Lecture" : "Section";
        var date = request.SessionDate.Date;

        var rows = _db.Attendance
            .Where(a => a.Kind == kind && a.RefId == request.RefId && a.SessionDate.Date == date)
            .ToList();

        foreach (var row in rows) _db.Attendance.Remove(row);
        if (rows.Count > 0)
        {
            await _db.SaveChangesAsync();
            _db.Flush();
        }

        return Ok(new { ok = true, removed = rows.Count, kind, refId = request.RefId, sessionDate = date.ToString("yyyy-MM-dd") });
    }

    /// <summary>
    /// إرجاع سطور حضور جلسة كما كانت بالظبط: نفس الطالب ونفس الحالة ونفس وقت ومَن سجّل.
    /// بيستخدمه الأدمن للإصلاح بعد حذف بالغلط، وبيكتب القيم الأصلية مش قيم اللحظة.
    /// </summary>
    [HttpPost("attendance/session/restore")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> RestoreSessionAttendance([FromBody] SessionRestoreRequest request)
    {
        if (request?.Rows == null || request.Rows.Count == 0)
            return BadRequest(new { message = "لا توجد صفوف في الطلب." });
        var kind = (request.Kind ?? string.Empty).Trim();
        if (!string.Equals(kind, "Lecture", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(kind, "Section", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "يجب أن يكون نوع الحضور Lecture أو Section." });
        kind = string.Equals(kind, "Lecture", StringComparison.OrdinalIgnoreCase) ? "Lecture" : "Section";
        var date = request.SessionDate.Date;

        var existing = _db.Attendance
            .Where(a => a.Kind == kind && a.RefId == request.RefId && a.SessionDate.Date == date)
            .Select(a => a.StudentId + "|" + a.SectionId)
            .ToHashSet();

        var inserted = 0;
        var skipped = 0;
        foreach (var row in request.Rows)
        {
            if (!Enum.TryParse<AttendanceStatus>(row.Status, true, out var status) || !Enum.IsDefined(status))
                return BadRequest(new { message = "حالة حضور غير معروفة في الصف: " + row.Status });

            var key = row.StudentId + "|" + row.SectionId;
            if (existing.Contains(key)) { skipped++; continue; }

            _db.Attendance.Add(new Attendance
            {
                StudentId = row.StudentId,
                SectionId = row.SectionId,
                Kind = kind,
                RefId = request.RefId,
                SessionDate = date,
                Status = status,
                RecordedById = row.RecordedById,
                RecordedByRole = row.RecordedByRole ?? string.Empty,
                RecordedAt = row.RecordedAt
            });
            existing.Add(key);
            inserted++;
        }

        if (inserted > 0)
        {
            _db.Data.Add(new DataLogEntry
            {
                EventAt = DateTime.UtcNow,
                TableName = "Attendance",
                RecordId = request.RefId,
                Action = "Insert",
                ActorRole = "Admin",
                Note = $"إرجاع حضور جلسة — {kind} {request.RefId} بتاريخ {date:yyyy-MM-dd} · {inserted} سطر · {skipped} موجود"
            });
            await _db.SaveChangesAsync();
            _db.Flush();
        }

        return Ok(new { ok = true, inserted, skipped, kind, refId = request.RefId, sessionDate = date.ToString("yyyy-MM-dd") });
    }

    /// <summary>
    /// توسيع الهيئة المعاونة والدكاترة وتوزيع السكاشن بقاعدة الخمسة أيام — عملية واحدة وحفظ واحد.
    /// </summary>
    /// <summary>تطبيق خطة جدول محسوبة برّه الخدمة — عملية واحدة وحفظ واحد.</summary>
    /// <summary>حذف صف حضور اتسجل بالغلط (أدمن) — بيرجّع عدد الصفوف اللي اتشالت.</summary>
    [HttpPost("attendance/remove")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> RemoveAttendance([FromBody] RemoveAttendanceRequest request)
    {
        if (request == null) return BadRequest(new { message = "طلب غير صالح." });
        var rows = _db.Attendance.Where(a => a.StudentId == request.StudentId
                                          && a.SectionId == request.SectionId
                                          && a.Kind == request.Kind
                                          && a.SessionDate.Date == request.Date.Date).ToList();
        foreach (var row in rows) _db.Attendance.Remove(row);
        if (rows.Count > 0)
        {
            await _db.SaveChangesAsync();
            _db.Flush();
        }
        return Ok(new { removed = rows.Count });
    }

    [HttpPost("timetable/apply")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> TimetableApplyEndpoint([FromBody] TimetableApply.Plan plan)
    {
        var result = TimetableApply.Apply(_db, plan);
        await _db.SaveChangesAsync();
        _db.Flush();
        return Ok(result);
    }

    [HttpPost("staff/expand")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ExpandStaff([FromQuery] bool apply = false,
        [FromQuery] int tas = 118, [FromQuery] int doctors = 40)
    {
        var result = StaffExpansion.Run(_db, apply, tas, doctors, await SharedPasswordHashAsync(null));
        if (apply)
        {
            await _db.SaveChangesAsync();
            _db.Flush();
        }
        return Ok(result);
    }

    /// <summary>خطة توزيع السكاشن على المعيدين بتدفق شاملة — قراءة فقط، ما بتغيّر أي حاجة.</summary>
    [HttpPost("staff/flow")]
    [Authorize(Roles = "Admin")]
    public IActionResult StaffFlowPlan([FromQuery] int tas = 118, [FromQuery] int cap = 2)
        => Ok(StaffFlow.Plan(_db, tas, cap));

    /// <summary>
    /// تصليح توزيع الطلبة على المقررات والسكشنات (مرة واحدة). ?apply=false = قراءة فقط.
    /// </summary>
    [HttpPost("enrollments/repair")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> RepairEnrollments([FromQuery] bool apply = false)
    {
        var result = EnrollmentRepair.Run(_db, apply);
        if (apply)
        {
            // المعدل المخزّن بيتظبط من الدرجات بعد التصليح عشان ميبقاش مخالف للواقع.
            var gpaIndex = GpaIndex.Build(_db, CurrentSemester);
            foreach (var user in _db.Users.Items.Where(u => u.Role == UserRole.Student))
            {
                if (gpaIndex.TryGetValue(user.Id, out var gpa)) user.Gpa = (double)gpa;
            }
            await _db.SaveChangesAsync();
            _db.RewireGraph();   // التسجيلات بقت على سكشنات تانية — العلاقات لازم تتبني من جديد
            _db.Flush();
        }
        return Ok(result);
    }

    /// <summary>إعادة بناء العلاقات في الذاكرة من غير أي تغيير في البيانات.</summary>
    [HttpPost("rewire")]
    [Authorize(Roles = "Admin")]
    public IActionResult Rewire()
    {
        _db.RewireGraph();
        return Ok(new { ok = true });
    }

    [HttpPost("flush")]
    public IActionResult Flush() => Ok(new { written = _db.Flush(), file = Path.GetFileName(_db.FilePath) });

    /// <summary>فحص صفوف الملف: بيرجّع الصفوف الغلط بس. مع ?fix=true بيشيلها ويسجلها في Data.</summary>
    [HttpGet("data-audit")]
    public IActionResult DataAudit([FromQuery] bool fix = false)
    {
        var report = DataValidation.Audit(_db, fix);
        return Ok(new
        {
            checkedRows = report.Checked,
            issues = report.Issues.Select(i => new { table = i.Table, id = i.Id, key = i.Key, problem = i.Problem }),
            issueCount = report.Issues.Count,
            fixedCount = report.Fixed
        });
    }

    /// <summary>آخر سطور سجل البيانات (شيت Data) — كل إضافة/تعديل/حذف بمين وامتى.</summary>
    [HttpGet("data-log")]
    public IActionResult DataLog([FromQuery] int take = 50)
    {
        if (take < 1 || take > 500) take = 50;
        return Ok(_db.Data.OrderByDescending(d => d.Id).Take(take).Select(d => new
        {
            id = d.Id,
            at = d.EventAt,
            table = d.TableName,
            recordId = d.RecordId,
            action = d.Action,
            field = d.FieldName,
            oldValue = d.OldValue,
            newValue = d.NewValue,
            actorId = d.ActorUserId,
            actorRole = d.ActorRole
        }));
    }

    /// <summary>قائمة انتظار سكشن وصل للحد الأقصى (طابور دائري).</summary>
    [HttpGet("sections/{id:int}/waitlist")]
    public IActionResult Waitlist(int id) => Ok(new
    {
        sectionId = id,
        capacity = SectionWaitingList.CapacityPerSection,
        waiting = _waitingList.Waiting(id)
    });
}

public class RemoveAttendanceRequest
{
    public int StudentId { get; set; }
    public int SectionId { get; set; }
    public string Kind { get; set; } = "Section";
    public DateTime Date { get; set; } = DateTime.UtcNow;
}
