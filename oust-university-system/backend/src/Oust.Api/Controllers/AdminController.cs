using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oust.Api.Data;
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
    private readonly AppDbContext _db;
    private readonly PasswordService _passwords;
    private readonly SessionDirectory _sessions;
    private readonly SectionWaitingList _waitingList;

    public AdminController(AppDbContext db, PasswordService passwords, SessionDirectory sessions, SectionWaitingList waitingList)
    {
        _db = db;
        _passwords = passwords;
        _sessions = sessions;
        _waitingList = waitingList;
    }

    [HttpGet("overview")]
    public async Task<ActionResult<OverviewDto>> Overview() => Ok(new OverviewDto
    {
        Faculties = await _db.Faculties.CountAsync(),
        Levels = await _db.Levels.CountAsync(),
        Students = await _db.Users.CountAsync(u => u.Role == UserRole.Student),
        Staff = await _db.Users.CountAsync(u => u.Role == UserRole.Doctor || u.Role == UserRole.Ta),
        Courses = await _db.Courses.CountAsync(),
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
            .Include(u => u.Faculty)
            .Include(u => u.Level)
            .Where(u => u.Role == UserRole.Student || u.Role == UserRole.Doctor || u.Role == UserRole.Ta);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(u => u.Username.Contains(term) || u.FullName.Contains(term));
        }
        if (facultyId.HasValue) query = query.Where(u => u.FacultyId == facultyId.Value);
        if (levelId.HasValue) query = query.Where(u => u.LevelId == levelId.Value);

        var total = await query.CountAsync();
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

        return Ok(new PagedUsersDto { Total = total, Page = page, PageSize = pageSize, Rows = rows });
    }

    [HttpPost("users")]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.FullName))
            return BadRequest(new { message = "الاسم مطلوب." });

        var faculty = await _db.Faculties.FirstOrDefaultAsync(f => f.Id == request.FacultyId);
        if (faculty == null) return BadRequest(new { message = "الكلية مطلوبة." });

        if (!Enum.TryParse<UserRole>(request.Role ?? "Student", true, out var role) || role == UserRole.Admin)
            return BadRequest(new { message = "الدور غير صالح." });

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
            var prefix = role == UserRole.Student
                ? $"{faculty.Code}-{level.Number}-"
                : (role == UserRole.Doctor ? $"DR-{faculty.Code}-" : $"TA-{faculty.Code}-");

            var existing = await _db.Users.CountAsync(u => u.Username.StartsWith(prefix));
            var next = existing + 1;
            do
            {
                username = prefix + (role == UserRole.Student ? next.ToString("0000") : next.ToString("00"));
                next++;
            } while (await _db.Users.AnyAsync(u => u.Username == username));
        }
        else if (await _db.Users.AnyAsync(u => u.Username == username))
        {
            return BadRequest(new { message = "الكود مستخدم بالفعل." });
        }

        var plainPassword = role == UserRole.Student
            ? SeedCatalog.StudentPassword
            : (role == UserRole.Doctor ? SeedCatalog.DoctorPassword : SeedCatalog.TaPassword);

        var user = new AppUser
        {
            Username = username,
            FullName = request.FullName.Trim(),
            Email = username.ToLowerInvariant() + "@oust.edu.eg",
            PasswordHash = _passwords.Hash(plainPassword),
            Role = role,
            FacultyId = faculty.Id,
            LevelId = role == UserRole.Student ? level.Id : (int?)null,
            MustChangePassword = role == UserRole.Student,
            IsActive = true
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return Ok(new { id = user.Id, code = user.Username, fullName = user.FullName });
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
            var hasSections = await _db.Sections.AnyAsync(s => s.DoctorId == id || s.TaId == id);
            if (hasSections)
                return BadRequest(new { message = "الدكتور/المعيد مسند لسكاشن. لازم تعيد إسناد السكاشن الأول." });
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
            return BadRequest(new { message = "كلمة المرور الجديدة لازم 8 حروف على الأقل." });

        var hash = _passwords.Hash(request.NewPassword);
        var updated = await _db.Users
            .Where(u => u.Role == UserRole.Student && u.LevelId == id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(u => u.PasswordHash, hash)
                .SetProperty(u => u.MustChangePassword, true));

        return Ok(new { updated });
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

        var query = _db.Users.Include(u => u.Faculty).Include(u => u.Level)
            .Where(u => u.Role == UserRole.Student);
        if (facultyId.HasValue) query = query.Where(u => u.FacultyId == facultyId.Value);

        var students = await query.ToListAsync();
        var array = students.ToArray();
        var stats = SortAlgorithms.MergeSort(array, (a, b) => b.Gpa.CompareTo(a.Gpa)); // تنازلي

        return Ok(new
        {
            total = students.Count,
            returned = Math.Min(take, students.Length),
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
                Gpa = u.Gpa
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
            var student = await _db.Users.Include(u => u.Faculty).Include(u => u.Level)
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
                    Gpa = student.Gpa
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

    /// <summary>قائمة انتظار سكشن وصل للحد الأقصى (طابور دائري).</summary>
    [HttpGet("sections/{id:int}/waitlist")]
    public IActionResult Waitlist(int id) => Ok(new
    {
        sectionId = id,
        capacity = SectionWaitingList.CapacityPerSection,
        waiting = _waitingList.Waiting(id)
    });
}
