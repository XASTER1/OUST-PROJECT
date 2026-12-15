using Oust.Api.Models;
using Oust.Api.Services;

namespace Oust.Api.Data.Excel;

/// <summary>
/// تهيئة أولية لقاعدة البيانات في ملف Excel — نفس منطق DbSeeder القديم بالحرف:
/// 4 كليات × 4 فرق، 80 مقرر، 160 سكشن، 20 دكتور و40 معيد (5 و10 لكل كلية)،
/// 7,200 حساب طالب (450 لكل فرقة)، تسجيلات ودرجات ورومات شات.
///
/// بتشتغل بس لو شيت Users فاضي، فلو الملف جاي معاه البيانات مش هتتغيّر.
/// </summary>
public static class ExcelSeeder
{
    private static readonly (string Name, decimal Weight, decimal Max)[] DefaultComponents =
    {
        ("الكويزات وأعمال السنة", 10m, 10m),
        ("العملي / المشروع", 10m, 10m),
        ("الميدتيرم", 20m, 20m),
        ("الامتحان النهائي", 60m, 60m)
    };

    public static void SeedIfEmpty(ExcelDataContext db, PasswordService passwords, IConfiguration config, ILogger logger)
    {
        var force = config.GetValue("Excel:Reseed", false);

        if (force)
        {
            logger.LogWarning("Excel:Reseed=true — إعادة بناء كل الجداول من الكتالوج (البيانات الحالية هتتستبدل).");
            Reset(db);
        }
        else if (db.Users.Any())
        {
            logger.LogInformation("ملف البيانات فيه حسابات بالفعل ({Count}) — تم تخطي التهيئة.", db.Users.Count());
            return;
        }

        var semester = config["Academy:Semester"] ?? SeedCatalog.Semester;
        logger.LogInformation("بدء تهيئة ملف البيانات…");

        db.SuppressLog = true;
        db.AutoSavePaused = true;

        // كلمة مرور واحدة لكل الحسابات: بنحسب الهاش مرة واحدة ونستخدمه للكل.
        // الكلمة نفسها مش موجودة في الكود: بتتقرأ من متغير بيئة وقت التهيئة،
        // ولو مش موجود بيتولّد واحد عشوائي ومش بيتحفظ في أي مكان كنص.
        var seedPassword = Environment.GetEnvironmentVariable("SEED_SHARED_PASSWORD");
        if (string.IsNullOrWhiteSpace(seedPassword)) seedPassword = Guid.NewGuid().ToString("N") + "Aa1!";
        var sharedHash = passwords.Hash(seedPassword);

        db.Users.Add(new AppUser
        {
            Username = SeedCatalog.AdminUsername,
            FullName = SeedCatalog.AdminFullName,
            Email = "admin@oust.edu.eg",
            PasswordHash = sharedHash,
            Role = UserRole.Admin,
            MustChangePassword = false,
            IsActive = true
        });

        foreach (var facultySeed in SeedCatalog.Faculties)
        {
            var faculty = new Faculty { Code = facultySeed.Code, NameAr = facultySeed.NameAr, NameEn = facultySeed.NameEn };
            db.Faculties.Add(faculty);

            foreach (var levelSeed in facultySeed.Levels)
            {
                var level = new Level { Number = levelSeed.Number, NameAr = levelSeed.NameAr, FacultyId = faculty.Id };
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
                        PrerequisiteCode = courseSeed.PrerequisiteCode ?? string.Empty,
                        FacultyId = faculty.Id
                    };
                    db.Courses.Add(course);

                    foreach (var (name, weight, max) in DefaultComponents)
                    {
                        db.GradeComponents.Add(new GradeComponent
                        {
                            CourseId = course.Id,
                            Name = name,
                            Weight = weight,
                            MaxScore = max
                        });
                    }
                }
            }
        }

        var facultyByCode = db.Faculties.Items.ToDictionary(f => f.Code);
        foreach (var staffSeed in SeedCatalog.Staff)
        {
            db.Users.Add(new AppUser
            {
                Username = staffSeed.Username,
                FullName = staffSeed.FullName,
                Email = staffSeed.Username.ToLowerInvariant() + "@oust.edu.eg",
                PasswordHash = sharedHash,
                Role = staffSeed.Role == "Doctor" ? UserRole.Doctor : UserRole.Ta,
                FacultyId = facultyByCode[staffSeed.FacultyCode].Id,
                MustChangePassword = false,
                IsActive = true
            });
        }

        var doctors = db.Users.Where(u => u.Role == UserRole.Doctor).OrderBy(u => u.Username).ToList();
        var assistants = db.Users.Where(u => u.Role == UserRole.Ta).OrderBy(u => u.Username).ToList();
        var courses = db.Courses.OrderBy(c => c.Id).ToList();
        // ------------------------------------------------------------------
        //  توزيع التدريس بالتخصص مش بالكلية:
        //  - التخصص = بادئة كود المقرر (MTH / PHY / CS / …).
        //  - كل دكتور بيدرّس مقررين بس من تخصصه، ونفس المقرر بيتدرّس في كل كلية بتاخده.
        //  - كل معيد بيتبع دكتوره (معيدين اتنين لكل دكتور) وبيدرّس نفس مقرراته.
        // ------------------------------------------------------------------
        var specialisations = BuildSpecialisations(courses);

        var doctorPlans = new Dictionary<int, List<string>>();
        var doctorTas = new Dictionary<int, List<int>>();
        for (var i = 0; i < doctors.Count; i++)
        {
            var doctor = doctors[i];
            var dept = specialisations[i % specialisations.Count];
            var codeA = dept.Codes[(i / specialisations.Count * 2) % dept.Codes.Count];
            var codeB = dept.Codes[((i / specialisations.Count * 2) + 1) % dept.Codes.Count];
            doctorPlans[doctor.Id] = codeB == codeA ? new List<string> { codeA } : new List<string> { codeA, codeB };
        }

        // كل معيد بيتبع دكتور، بالترتيب (2 معيدين لكل دكتور).
        for (var i = 0; i < assistants.Count; i++)
        {
            var doctor = doctors[i % doctors.Count];
            if (!doctorTas.TryGetValue(doctor.Id, out var list)) doctorTas[doctor.Id] = list = new List<int>();
            list.Add(assistants[i].Id);
        }

        // خريطة: كود المقرر → الدكاترة اللي بيدرّسوه
        var doctorsByCode = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in doctorPlans)
        {
            foreach (var code in pair.Value)
            {
                if (!doctorsByCode.TryGetValue(code, out var list)) doctorsByCode[code] = list = new List<int>();
                list.Add(pair.Key);
            }
        }

        // ------------------------------------------------------------------
        //  جدول حقيقي بلا تعارض:
        //  - 6 مواعيد × 5 أيام = 30 خانة لكل كلية.
        //  - كل فرقة ليها بلوك محاضرات ثابت (5 خانات)، فالفرقة واللي بعدها مابيتصادموش.
        //  - السكاشن بتاخد الخانات من 20 لـ29، ومزحزحة بمقدار الفرقة عشان سكاشن
        //    الفرقة اللي بعدها ماتقعش على نفس الخانة.
        //  النتيجة: أي طالب (5 أو 6 أو 7 مقررات) ماعندهوش تعارض.
        // ------------------------------------------------------------------
        var slots = new[]
        {
            ("08:00", "09:30"), ("09:30", "11:00"), ("11:00", "12:30"),
            ("12:30", "14:00"), ("14:00", "15:30"), ("15:30", "17:00")
        };
        var days = new[] { "الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس" };

        var combos = new List<(string Day, string Start, string End)>();
        foreach (var day in days)
        {
            foreach (var slot in slots) combos.Add((day, slot.Item1, slot.Item2));
        }

        const int lectureBlockSize = 5;
        const int sectionBlockStart = 20;

        var courseCounter = 0;
        var coursesByLevel = courses
            .GroupBy(c => new { c.FacultyId, c.LevelNumber })
            .OrderBy(g => g.Key.FacultyId).ThenBy(g => g.Key.LevelNumber)
            .ToList();

        foreach (var group in coursesByLevel)
        {
            var levelNumber = group.Key.LevelNumber;
            var index = 0;

            foreach (var course in group.OrderBy(c => c.Code))
            {
                var candidates = doctorsByCode.TryGetValue(course.Code, out var list) && list.Count > 0
                    ? list
                    : doctors.Select(d => d.Id).ToList();

                var doctorId = candidates[courseCounter % candidates.Count];
                var tasOfDoctor = doctorTas.TryGetValue(doctorId, out var tas) && tas.Count > 0
                    ? tas
                    : assistants.Select(a => a.Id).ToList();

                var lectureSlot = combos[(levelNumber - 1) * lectureBlockSize + index];
                var lecture = new Lecture
                {
                    CourseId = course.Id,
                    DoctorId = doctorId,
                    Day = lectureSlot.Day,
                    StartTime = lectureSlot.Start,
                    EndTime = lectureSlot.End,
                    Room = $"مدرج {course.FacultyId}-{200 + (levelNumber - 1) * 10 + index}",
                    Capacity = 200
                };
                db.Lectures.Add(lecture);

                for (var k = 0; k < 2; k++)
                {
                    // السكاشن كانت كلها بتقع في الأربع والخميس (فهرس 20..29). خليها تلف على الأسبوع كله.
                    var sectionSlot = combos[(sectionBlockStart + 2 * index + k + levelNumber * 3) % combos.Count];
                    db.Sections.Add(new Section
                    {
                        CourseId = course.Id,
                        LectureId = lecture.Id,
                        TaId = tasOfDoctor[k % tasOfDoctor.Count],
                        Day = sectionSlot.Day,
                        StartTime = sectionSlot.Start,
                        EndTime = sectionSlot.End,
                        Room = $"قاعة {course.FacultyId}-{100 + index * 10 + k}",
                        Capacity = 60
                    });
                }

                index++;
                courseCounter++;
            }
        }

        var levels = db.Levels.OrderBy(l => l.FacultyId).ThenBy(l => l.Number).ToList();
        var first = SeedCatalog.FirstNames;
        var family = SeedCatalog.FamilyNames;

        foreach (var level in levels)
        {
            var facultyCode = db.Faculties.First(f => f.Id == level.FacultyId).Code;
            for (var i = 1; i <= SeedCatalog.StudentsPerLevel; i++)
            {
                var code = $"{facultyCode}-{level.Number}-{i:0000}";
                var seed = Hash(code);
                db.Users.Add(new AppUser
                {
                    Username = code,
                    FullName = $"{first[seed % first.Length]} {family[(seed >> 5) % family.Length]} {family[(seed >> 11) % family.Length]}",
                    Email = $"{facultyCode.ToLowerInvariant()}{level.Number}{i:0000}@student.oust.edu.eg",
                    PasswordHash = sharedHash,
                    Role = UserRole.Student,
                    FacultyId = level.FacultyId,
                    LevelId = level.Id,
                    MustChangePassword = false,
                    IsActive = true,
                    Gpa = Math.Round(1.90 + (seed % 220) / 100.0, 2)
                });
            }
        }

        foreach (var faculty in db.Faculties.OrderBy(f => f.Id))
        {
            db.ChatRooms.Add(new ChatRoom
            {
                Name = faculty.NameAr + " — روم الكلية",
                Type = ChatRoomType.Faculty,
                FacultyId = faculty.Id,
                Description = "روم عام لكل طلاب وهيئة تدريس " + faculty.NameAr
            });
        }
        foreach (var level in db.Levels.OrderBy(l => l.Id))
        {
            var facultyName = db.Faculties.First(f => f.Id == level.FacultyId).NameAr;
            db.ChatRooms.Add(new ChatRoom
            {
                Name = level.NameAr + " — " + facultyName,
                Type = ChatRoomType.Level,
                FacultyId = level.FacultyId,
                LevelId = level.Id,
                Description = "روم " + level.NameAr + " — " + facultyName
            });
        }

        foreach (var room in db.ChatRooms.Where(r => r.Type == ChatRoomType.Faculty).ToList())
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

        // التسجيلات: عدد المقررات بيختلف من طالب لطالب حسب معدله وفرقته (5 أو 6 أو 7):
        // المعدل العالي بياخد مقرر أو اتنين زيادة من الفرقة اللي بعدها،
        // وطلاب الفرقة الرابعة عندهم سقف 6 لأن مشروع التخرج بياخد وقت أكبر.
        var students = db.Users.Where(u => u.Role == UserRole.Student).ToList();
        // كل سكاشن المادة مرتّبة: التسجيل بيختار سكشن وقته فاضي للطالب، مش أول سكشن وبس.
        var sectionsByCourse = db.Sections.Items
            .GroupBy(s => s.CourseId)
            .ToDictionary(g => g.Key, g => g.OrderBy(s => s.Id).ToList());
        var lecturesByCourse = db.Lectures.Items
            .GroupBy(l => l.CourseId)
            .ToDictionary(g => g.Key, g => g.OrderBy(l => l.Id).First());

        var componentsByCourse = db.GradeComponents.Items
            .GroupBy(c => c.CourseId)
            .ToDictionary(g => g.Key, g => g.OrderBy(c => c.Id).ToList());

        var coursesByFacultyLevel = courses
            .GroupBy(c => new { c.FacultyId, c.LevelNumber })
            .ToDictionary(g => (g.Key.FacultyId, g.Key.LevelNumber), g => g.OrderBy(c => c.Code).ToList());

        var courseCounts = new Dictionary<int, int>();

        foreach (var student in students)
        {
            var level = db.Levels.First(l => l.Id == student.LevelId);
            var own = coursesByFacultyLevel.TryGetValue((student.FacultyId ?? 0, level.Number), out var ownCourses)
                ? ownCourses
                : new List<Course>();

            var target = student.Gpa >= 3.5 ? 7 : (student.Gpa >= 2.75 ? 6 : 5);
            if (level.Number == 4) target = Math.Min(target, 6);

            var plan = own.Take(target).ToList();

            // لو الفرقة اللي بعدها موجودة، بنكمّل من مقرراتها (مقررات مقدّمة)
            var nextLevel = level.Number + 1;
            if (plan.Count < target && coursesByFacultyLevel.TryGetValue((student.FacultyId ?? 0, nextLevel), out var nextCourses))
            {
                plan.AddRange(nextCourses.Take(target - plan.Count));
            }

            courseCounts[student.Id] = plan.Count;

            // أوقات محاضرات مقررات الطالب: أي سكشن يقع فيها مش مناسب.
            var busySlots = new HashSet<(string Day, int Slot)>();
            foreach (var c in plan)
                if (lecturesByCourse.TryGetValue(c.Id, out var lec) && TimetableRecolorer.SlotIndex(lec.StartTime) >= 0)
                    busySlots.Add((lec.Day, TimetableRecolorer.SlotIndex(lec.StartTime)));

            foreach (var course in plan)
            {
                if (!sectionsByCourse.TryGetValue(course.Id, out var candidates) || candidates.Count == 0) continue;

                // أول سكشن وقته مش متعارض مع اللي الطالب خده؛ لو كله متعارض بناخد الأول.
                var section = candidates.FirstOrDefault(sec =>
                {
                    var si = TimetableRecolorer.SlotIndex(sec.StartTime);
                    return si >= 0 && !busySlots.Contains((sec.Day, si));
                }) ?? candidates[0];
                var picked = TimetableRecolorer.SlotIndex(section.StartTime);
                if (picked >= 0) busySlots.Add((section.Day, picked));

                var enrollment = new Enrollment
                {
                    StudentId = student.Id,
                    SectionId = section.Id,
                    CourseId = course.Id,
                    Semester = semester,
                    Status = EnrollmentStatus.Enrolled,
                    CreatedAt = DateTime.UtcNow
                };
                db.Enrollments.Add(enrollment);

                if (!componentsByCourse.TryGetValue(course.Id, out var components)) continue;
                foreach (var component in components)
                {
                    var seed = Hash(enrollment.Id * 7919L + component.Id * 104729L);
                    var percent = 52 + (seed % 46);
                    db.GradeEntries.Add(new GradeEntry
                    {
                        EnrollmentId = enrollment.Id,
                        ComponentId = component.Id,
                        Score = Math.Round(percent * component.MaxScore / 100m, 2),
                        EnteredAt = DateTime.UtcNow
                    });
                }
            }
        }

        // ------------------------------------------------------------------
        //  حضور وغياب: بنخزّن الغياب بس (سطر لكل غيبة)، والنسبة بتتحسب من عدد
        //  المحاضرات/السكاشن الكلي. كل طالب عنده نسبة مختلفة (ثابتة بالهاش).
        // ------------------------------------------------------------------
        var lectureByCourse = db.Lectures.Items.GroupBy(l => l.CourseId).ToDictionary(g => g.Key, g => g.First());
        var sectionByCourse = db.Sections.Items.GroupBy(s => s.CourseId).ToDictionary(g => g.Key, g => g.OrderBy(s => s.Id).First());
        var lectureOfSection = db.Sections.Items.ToDictionary(s => s.Id, s => s.LectureId);

        // الغياب مش متساوي: أغلب الطلاب منتظمين، ونسبة صغيرة بتعدّي حد الـ75%.
        // بنخزّن الغياب بس (سطر لكل غيبة) عشان الملف مايكبرش بلا داعي.
        foreach (var enrollment in db.Enrollments.Items.ToList())
        {
            if (!lectureByCourse.TryGetValue(enrollment.CourseId, out var lecture)) continue;
            if (!sectionByCourse.TryGetValue(enrollment.CourseId, out var section)) continue;

            var seed = Hash(enrollment.Id * 104729L);
            var roll = seed % 100;
            var absences = roll < 8 ? 4 : (roll < 33 ? 1 + (seed >> 5) % 2 : 0);
            if (absences == 0) continue;

            var isLecture = (seed & 1) == 0;
            for (var i = 0; i < absences; i++)
            {
                db.Attendance.Add(new Attendance
                {
                    StudentId = enrollment.StudentId,
                    SectionId = section.Id,
                    Kind = isLecture ? "Lecture" : "Section",
                    RefId = isLecture ? lecture.Id : section.Id,
                    SessionDate = DateTime.UtcNow.Date.AddDays(-7 * (i + 1)),
                    Status = AttendanceStatus.Absent,
                    RecordedById = isLecture ? lecture.DoctorId : section.TaId,
                    RecordedByRole = isLecture ? "Doctor" : "Ta",
                    RecordedAt = DateTime.UtcNow.Date.AddDays(-7 * (i + 1))
                });
            }
        }

        db.AutoSavePaused = false;
        db.ClearSuppressAfterFlush = true;
        db.Data.Add(new DataLogEntry
        {
            EventAt = DateTime.UtcNow,
            TableName = "All",
            RecordId = 0,
            Action = "Seed",
            NewValue = $"تهيئة أولية: {db.Users.Count()} مستخدم، {db.Courses.Count()} مقرر، {db.Sections.Count()} Section، {db.Enrollments.Count()} تسجيل",
            ActorUserId = null,
            ActorRole = "System",
            Note = "تهيئة ملف البيانات"
        });

        // كتابة فورية: التهيئة لازم تخلص قبل ما الـAPI يبدأ يستقبل طلبات.
        db.Flush();

        logger.LogInformation(
            "تمت التهيئة: {Students} طالب، {Doctors} دكتور، {Tas} معيد، {Courses} مقرر، {Sections} Section، {Enrollments} تسجيل، {Grades} درجة.",
            students.Count, doctors.Count, assistants.Count, courses.Count, db.Sections.Count(), db.Enrollments.Count(), db.GradeEntries.Count());
    }

    private sealed record Specialisation(string Department, List<string> Codes);

    /// <summary>تجميع أكواد المقررات في تخصصات حسب بادئة الكود (MTH101 → MTH).</summary>
    private static List<Specialisation> BuildSpecialisations(List<Course> courses)
    {
        var groups = courses
            .Select(c => c.Code)
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .GroupBy(code => new string(code.TakeWhile(char.IsLetter).ToArray()).ToUpperInvariant())
            .OrderBy(g => g.Key)
            .Select(g => new Specialisation(g.Key, g.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList()))
            .ToList();

        return groups.Count > 0 ? groups : new List<Specialisation> { new("GEN", courses.Select(c => c.Code).ToList()) };
    }

    /// <summary>تفريغ كل الجداول في الذاكرة قبل إعادة التوليد — الشيتات التصميمية (README/PAGES/…) مش بتتلمس.</summary>
    private static void Reset(ExcelDataContext db)
    {
        db.Users.Load(Array.Empty<AppUser>());
        db.Levels.Load(Array.Empty<Level>());
        db.Faculties.Load(Array.Empty<Faculty>());
        db.Courses.Load(Array.Empty<Course>());
        db.GradeComponents.Load(Array.Empty<GradeComponent>());
        db.Lectures.Load(Array.Empty<Lecture>());
        db.Sections.Load(Array.Empty<Section>());
        db.Attendance.Load(Array.Empty<Attendance>());
        db.Enrollments.Load(Array.Empty<Enrollment>());
        db.GradeEntries.Load(Array.Empty<GradeEntry>());
        db.ChatRooms.Load(Array.Empty<ChatRoom>());
        db.ChatMessages.Load(Array.Empty<ChatMessage>());
        db.LoginSessions.Load(Array.Empty<LoginSession>());
        db.Data.Load(Array.Empty<DataLogEntry>());
    }

    /// <summary>هاش ثابت (FNV-1a) لتوليد أسماء ومعدلات ودرجات ثابتة لكل كود.</summary>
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

    private static int Hash(long value) => Hash(value.ToString(System.Globalization.CultureInfo.InvariantCulture));
}
