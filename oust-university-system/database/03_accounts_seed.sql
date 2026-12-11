-- =====================================================================
-- 03_accounts_seed.sql — 7200 حساب طالب (450 × 4 فرق × 4 كليات) + تسجيلات + درجات
-- مولّد آليًا بواسطة database/tools/generate_seed.py
-- كلمة مرور مؤقتة لكل طالب على حدة: Oust@ + آخر 4 من كوده (MustChangePassword = 1)
-- =====================================================================
SET NOCOUNT ON;
GO

-- جدول أسماء مؤقت لتوليد أسماء عربية متنوعة بدون كتابة 7200 اسم يدويًا
CREATE TABLE #First (i INT IDENTITY(0,1) PRIMARY KEY, v NVARCHAR(60) NOT NULL);
INSERT INTO #First (v) VALUES
    (N'أحمد'),
    (N'محمد'),
    (N'مصطفى'),
    (N'يوسف'),
    (N'عمر'),
    (N'كريم'),
    (N'زياد'),
    (N'مروان'),
    (N'حسن'),
    (N'إبراهيم'),
    (N'مريم'),
    (N'سارة'),
    (N'نور'),
    (N'هبة'),
    (N'ياسمين'),
    (N'دينا'),
    (N'أمنية'),
    (N'فاطمة'),
    (N'رنا'),
    (N'سلمى'),
    (N'خالد'),
    (N'طارق'),
    (N'عمرو'),
    (N'شريف'),
    (N'وليد'),
    (N'هاني'),
    (N'أيمن'),
    (N'سيف'),
    (N'عادل'),
    (N'منى'),
    (N'نادية'),
    (N'ريم'),
    (N'شيماء'),
    (N'إسراء'),
    (N'آية'),
    (N'مايا'),
    (N'جنى'),
    (N'لمى'),
    (N'حنين'),
    (N'بسنت');
CREATE TABLE #Family (i INT IDENTITY(0,1) PRIMARY KEY, v NVARCHAR(60) NOT NULL);
INSERT INTO #Family (v) VALUES
    (N'عبد الله'),
    (N'السيد'),
    (N'حسين'),
    (N'الشريف'),
    (N'فؤاد'),
    (N'رمضان'),
    (N'النجار'),
    (N'منصور'),
    (N'عبد الرحمن'),
    (N'الطحاوي'),
    (N'سليمان'),
    (N'الشناوي'),
    (N'زكي'),
    (N'عوض'),
    (N'الشامي'),
    (N'الجندي'),
    (N'بدوي'),
    (N'الفقي'),
    (N'نصار'),
    (N'الزيات'),
    (N'سالم'),
    (N'قنديل'),
    (N'مرسي'),
    (N'عبد العزيز'),
    (N'الشاذلي'),
    (N'حجازي'),
    (N'درويش'),
    (N'عبد الحميد'),
    (N'الغزالي'),
    (N'السقا'),
    (N'الليثي'),
    (N'بركات'),
    (N'صقر'),
    (N'الديب'),
    (N'عرفة'),
    (N'الحلواني'),
    (N'شلبي'),
    (N'عبد المقصود');

DECLARE @count_first INT = (SELECT COUNT(*) FROM #First);
DECLARE @count_family INT = (SELECT COUNT(*) FROM #Family);

-- توليد الطلاب: كود = <كود الكلية>-<الفرقة>-<0001..0450>
;WITH nums AS (
    SELECT TOP (450) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
    FROM sys.all_objects a CROSS JOIN sys.all_objects b
)
;WITH raw AS (
    SELECT f.Id AS FacultyId, l.Id AS LevelId, l.Number, nums.n,
           f.Code + '-' + CAST(l.Number AS NVARCHAR(2)) + '-' + RIGHT('0000' + CAST(nums.n AS NVARCHAR(4)), 4) AS Username
    FROM nums CROSS JOIN Levels l JOIN Faculties f ON f.Id = l.FacultyId
)
INSERT INTO Users (Username, FullName, Email, PasswordHash, Role, FacultyId, LevelId, MustChangePassword, IsActive, CreatedAt, Gpa)
SELECT
    r.Username,
    (SELECT v FROM #First WHERE i = ((r.LevelId * 37 + r.n * 13) %% @count_first)) + N' ' +
    (SELECT v FROM #Family WHERE i = ((r.LevelId * 17 + r.n * 7) %% @count_family)) + N' ' +
    (SELECT v FROM #Family WHERE i = ((r.LevelId * 29 + r.n * 11) %% @count_family)),
    LOWER(r.Username) + '@student.oust.edu.eg',
    -- كلمة مرور مؤقتة خاصة بكل طالب: Oust@ + آخر 4 حروف من الكود (الـAPI بيرقّيها لـPBKDF2 أول دخول)
    N'TEMP$' + r.Username, 'Student', r.FacultyId, r.LevelId, 1, 1, SYSUTCDATETIME(),
    CAST(1.90 + ((r.LevelId * 13 + r.n * 29) %% 220) / 100.0 AS FLOAT)
FROM raw r;
GO

-- تسجيل كل طالب في السكشن الأول لكل مقررات فرقته
INSERT INTO Enrollments (StudentId, SectionId, CourseId, Semester, Status, CreatedAt)
SELECT u.Id, sec.Id, c.Id, N'خريف 2026', 'Enrolled', SYSUTCDATETIME()
FROM Users u
JOIN Levels l ON l.Id = u.LevelId
JOIN Courses c ON c.FacultyId = u.FacultyId AND c.LevelNumber = l.Number
CROSS APPLY (SELECT TOP 1 s.Id FROM Sections s WHERE s.CourseId = c.Id ORDER BY s.Id) sec
WHERE u.Role = 'Student';
GO

-- درجات تأسيسية ثابتة لكل مكوّن (52%..97% من الدرجة العظمى) — قابلة للتعديل من شاشة الدكتور
INSERT INTO GradeEntries (EnrollmentId, ComponentId, Score, EnteredById, EnteredAt)
SELECT e.Id, gc.Id,
       CAST((52 + (ABS(CHECKSUM(e.Id * 7919 + gc.Id * 104729)) %% 46)) * gc.MaxScore / 100.0 AS DECIMAL(6,2)),
       NULL, SYSUTCDATETIME()
FROM Enrollments e JOIN GradeComponents gc ON gc.CourseId = e.CourseId;
GO

DROP TABLE #First;
DROP TABLE #Family;
GO

PRINT '03_accounts_seed.sql: done';
