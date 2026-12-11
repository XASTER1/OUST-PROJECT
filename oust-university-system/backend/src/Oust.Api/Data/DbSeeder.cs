using Microsoft.EntityFrameworkCore;
using Oust.Api.Models;
using Oust.Api.Services;

namespace Oust.Api.Data;

/// <summary>
/// تهيئة قاعدة البيانات عند أول تشغيل: 4 كليات × 4 فرق، 80 مقرر، 160 سكشن،
/// 16 عضو هيئة تدريس، 7200 حساب طالب (450 لكل فرقة)، تسجيلات، درجات، ورومات شات.
/// البذرة متكررة الأمان: لو فيه مستخدمين بالفعل بترجع فورًا.
/// </summary>
public static class DbSeeder
{
    private static readonly (string Name, decimal Weight, decimal Max)[] DefaultComponents =
    {
        ("الكويزات وأعمال السنة", 10m, 10m),
        ("العملي / المشروع", 10m, 10m),
        ("الميدتيرم", 20m, 20m),
        ("الامتحان النهائي", 60m, 60m)
    };

    public static async Task SeedAsync(AppDbContext db, PasswordService passwords, IConfiguration config, ILogger logger)
    {
        if (await db.Users.AnyAsync())
        {
            logger.LogInformation("قاعدة البيانات فيها بيانات بالفعل — تم تخطي التهيئة.");
            return;
        }

        var semester = config["Academy:Semester"] ?? SeedCatalog.Semester;
        logger.LogInformation("بدء تهيئة قاعدة البيانات…");

        // ---------- الإدارة ----------
        db.Users.Add(new AppUser
        {
            Username = SeedCatalog.AdminUsername,
            FullName = SeedCatalog.AdminFullName,
            Email = "admin@oust.edu.eg",
            PasswordHash = passwords.Hash(SeedCatalog.AdminPassword),
            Role = UserRole.Admin,
            MustChangePassword = false,
            IsActive = true
        });

        // ---------- الكليات والفرق والمقررات ----------
        foreach (var facultySeed in SeedCatalog.Faculties)
        {
            var faculty = new Faculty
            {
                Code = facultySeed.Code,
                NameAr = facultySeed.NameAr,
                NameEn = facultySeed.NameEn
            };
            db.Faculties.Add(faculty);

            foreach (var levelSeed in facultySeed.Levels)
            {
                var level = new Level { Number = levelSeed.Number, NameAr = levelSeed.NameAr, Faculty = faculty };
                db.Levels.Add(level);

                foreach (var courseSeed in levelSeed.Courses)
                {
                    var course = new Course
                    {
                        Code = courseSeed.Code,
                        NameAr = courseSeed.NameAr,
                        CreditHours = courseSeed.CreditHours,
                        LevelNumber = levelSeed.Number,
                        Description = "يغطي المقرر: " + string.Join("، ", courseSeed.Topics.Split('|')) + ".",
                        Topics = courseSeed.Topics,
                        PrerequisiteCode = courseSeed.PrerequisiteCode,
                        Faculty = faculty
                    };
                    foreach (var (name, weight, max) in DefaultComponents)
                    {
                        course.Components.Add(new GradeComponent { Name = name, Weight = weight, MaxScore = max });
                    }
                    db.Courses.Add(course);
                }
            }
        }

        await db.SaveChangesAsync();

        // ---------- الهيئة المعاونة ----------
        var facultyByCode = await db.Faculties.ToDictionaryAsync(f => f.Code);
        foreach (var staffSeed in SeedCatalog.Staff)
        {
            db.Users.Add(new AppUser
            {
                Username = staffSeed.Username,
                FullName = staffSeed.FullName,
                Email = staffSeed.Username.ToLowerInvariant() + "@oust.edu.eg",
                PasswordHash = passwords.Hash(staffSeed.Password),
                Role = staffSeed.Role == "Doctor" ? UserRole.Doctor : UserRole.Ta,
                FacultyId = facultyByCode[staffSeed.FacultyCode].Id,
                MustChangePassword = false,
                IsActive = true
            });
        }
        await db.SaveChangesAsync();

        // ---------- السكاشن ----------
        var doctors = await db.Users.Where(u => u.Role == UserRole.Doctor).ToListAsync();
        var assistants = await db.Users.Where(u => u.Role == UserRole.Ta).ToListAsync();
        var courses = await db.Courses.Include(c => c.Components).ToListAsync();
        var days = new[] { "الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس" };
        var slots = new[]
        {
            ("08:00", "09:30"), ("09:30", "11:00"), ("11:00", "12:30"), ("12:30", "14:00"), ("14:00", "15:30")
        };

        var courseIndex = 0;
        foreach (var course in courses.OrderBy(c => c.Id))
        {
            for (var k = 0; k < 2; k++)
            {
                var facDoctors = doctors.Where(d => d.FacultyId == course.FacultyId).OrderBy(d => d.Id).ToList();
                var facTas = assistants.Where(t => t.FacultyId == course.FacultyId).OrderBy(t => t.Id).ToList();
                if (facDoctors.Count == 0 || facTas.Count == 0) continue;

                var slot = slots[(courseIndex + k) % slots.Length];
                db.Sections.Add(new Section
                {
                    CourseId = course.Id,
                    DoctorId = facDoctors[k % facDoctors.Count].Id,
                    TaId = facTas[k % facTas.Count].Id,
                    Day = days[(courseIndex * 2 + k) % days.Length],
                    StartTime = slot.Item1,
                    EndTime = slot.Item2,
                    Room = $"قاعة {course.FacultyId}-{100 + courseIndex * 10 + k}",
                    Capacity = 60
                });
            }
            courseIndex++;
        }
        await db.SaveChangesAsync();

        // ---------- الطلاب: 450 لكل فرقة ----------
        var levels = await db.Levels.Include(l => l.Faculty).ToListAsync();
        var first = SeedCatalog.FirstNames;
        var family = SeedCatalog.FamilyNames;

        foreach (var level in levels.OrderBy(l => l.FacultyId).ThenBy(l => l.Number))
        {
            // كلمة مرور مؤقتة لكل طالب على حدة (مش موحّدة): Oust@ + آخر 4 من كوده.
            // بنحفظ علامة TEMP$ والـAPI بيرقّيها لـPBKDF2 عند أول دخول.
            for (var i = 1; i <= SeedCatalog.StudentsPerLevel; i++)
            {
                var code = $"{level.Faculty.Code}-{level.Number}-{i:0000}";
                var seed = Hash(code);
                db.Users.Add(new AppUser
                {
                    Username = code,
                    FullName = $"{first[seed % first.Length]} {family[(seed >> 5) % family.Length]} {family[(seed >> 11) % family.Length]}",
                    Email = $"{level.Faculty.Code.ToLowerInvariant()}{level.Number}{i:0000}@student.oust.edu.eg",
                    PasswordHash = TempPasswordPolicy.MarkerFor(code),
                    Role = UserRole.Student,
                    FacultyId = level.FacultyId,
                    LevelId = level.Id,
                    MustChangePassword = true,
                    IsActive = true,
                    Gpa = Math.Round(1.90 + (seed % 220) / 100.0, 2)
                });
            }
            await db.SaveChangesAsync();
        }

        // ---------- رومات الشات ----------
        var rooms = new List<ChatRoom>();
        foreach (var faculty in await db.Faculties.OrderBy(f => f.Id).ToListAsync())
        {
            rooms.Add(new ChatRoom
            {
                Name = faculty.NameAr + " — روم الكلية",
                Type = ChatRoomType.Faculty,
                FacultyId = faculty.Id,
                Description = "روم عام لكل طلاب وهيئة تدريس " + faculty.NameAr
            });
        }
        foreach (var level in await db.Levels.Include(l => l.Faculty).OrderBy(l => l.Id).ToListAsync())
        {
            rooms.Add(new ChatRoom
            {
                Name = level.NameAr + " — " + level.Faculty.NameAr,
                Type = ChatRoomType.Level,
                FacultyId = level.FacultyId,
                LevelId = level.Id,
                Description = "روم " + level.NameAr + " — " + level.Faculty.NameAr
            });
        }
        db.ChatRooms.AddRange(rooms);
        await db.SaveChangesAsync();

        // ---------- رسالة ترحيب في كل روم كلية ----------
        foreach (var room in rooms.Where(r => r.Type == ChatRoomType.Faculty))
        {
            var doctor = doctors.FirstOrDefault(d => d.FacultyId == room.FacultyId);
            if (doctor == null) continue;
            db.ChatMessages.Add(new ChatMessage
            {
                RoomId = room.Id,
                SenderId = doctor.Id,
                Body = "أهلاً بكم. أي استفسار عن الجداول أو الدرجات اكتبوه هنا.",
                SentAt = DateTime.UtcNow
            });
        }
        await db.SaveChangesAsync();

        // ---------- التسجيلات والدرجات (set-based أسرع بكتير من EF لكل صف) ----------
        var enrolled = await db.Database.ExecuteSqlRawAsync(@"
INSERT INTO Enrollments (StudentId, SectionId, CourseId, Semester, Status, CreatedAt)
SELECT u.Id, sec.Id, c.Id, {0}, 'Enrolled', SYSUTCDATETIME()
FROM Users u
JOIN Levels l ON l.Id = u.LevelId
JOIN Courses c ON c.FacultyId = u.FacultyId AND c.LevelNumber = l.Number
CROSS APPLY (SELECT TOP 1 s.Id FROM Sections s WHERE s.CourseId = c.Id ORDER BY s.Id) sec
WHERE u.Role = 'Student';", semester);

        var graded = await db.Database.ExecuteSqlRawAsync(@"
INSERT INTO GradeEntries (EnrollmentId, ComponentId, Score, EnteredById, EnteredAt)
SELECT e.Id, gc.Id,
       CAST((52 + (ABS(CHECKSUM(e.Id * 7919 + gc.Id * 104729)) % 46)) * gc.MaxScore / 100.0 AS DECIMAL(6,2)),
       NULL, SYSUTCDATETIME()
FROM Enrollments e
JOIN GradeComponents gc ON gc.CourseId = e.CourseId;");

        logger.LogInformation("تمت التهيئة: {Students} طالب، {Courses} مقرر، {Sections} سكشن، {Enrollments} تسجيل، {Grades} درجة.",
            await db.Users.CountAsync(u => u.Role == UserRole.Student),
            await db.Courses.CountAsync(),
            await db.Sections.CountAsync(),
            enrolled,
            graded);
    }

    /// <summary>هاش ثابت (FNV-1a) لتوليد أسماء ومعدلات ثابتة لكل كود.</summary>
    private static int Hash(string value)
    {
        unchecked
        {
            var hash = 2166136261u;
            foreach (var ch in value)
            {
                hash ^= ch;
                hash *= 16777619u;
            }
            return (int)(hash & 0x7FFFFFFF);
        }
    }
}
