-- =====================================================================
-- 04_verify.sql — تحقق سريع بعد تشغيل 01 + 02 + 03
-- الأعداد المتوقعة: 4 كليات، 16 فرقة، 80 مقرر، 320 مكوّن، 160 سكشن،
-- 7217 مستخدم (7200 طالب + 16 هيئة + 1 إدارة)، 36000 تسجيل، 144000 درجة، 20 روم
-- =====================================================================
USE OustUniversity;
GO

SELECT 'Faculties' AS Entity, COUNT(*) AS Actual, 4 AS Expected FROM dbo.Faculties
UNION ALL SELECT 'Levels', COUNT(*), 16 FROM dbo.Levels
UNION ALL SELECT 'Courses', COUNT(*), 80 FROM dbo.Courses
UNION ALL SELECT 'GradeComponents', COUNT(*), 320 FROM dbo.GradeComponents
UNION ALL SELECT 'Sections', COUNT(*), 160 FROM dbo.Sections
UNION ALL SELECT 'Students', COUNT(*), 7200 FROM dbo.Users WHERE Role = N'Student'
UNION ALL SELECT 'Staff', COUNT(*), 16 FROM dbo.Users WHERE Role IN (N'Doctor', N'Ta')
UNION ALL SELECT 'Admins', COUNT(*), 1 FROM dbo.Users WHERE Role = N'Admin'
UNION ALL SELECT 'Enrollments', COUNT(*), 36000 FROM dbo.Enrollments
UNION ALL SELECT 'GradeEntries', COUNT(*), 144000 FROM dbo.GradeEntries
UNION ALL SELECT 'ChatRooms', COUNT(*), 20 FROM dbo.ChatRooms;
GO

-- توزيع الطلاب على الفرق (لازم 450 في كل صف)
SELECT f.Code AS Faculty, l.Number AS Level, COUNT(u.Id) AS Students
FROM dbo.Levels l
JOIN dbo.Faculties f ON f.Id = l.FacultyId
LEFT JOIN dbo.Users u ON u.LevelId = l.Id AND u.Role = N'Student'
GROUP BY f.Code, l.Number
ORDER BY f.Code, l.Number;
GO

-- أي طالب بلا تسجيل؟ (لازم صفر)
SELECT COUNT(*) AS StudentsWithoutEnrollment
FROM dbo.Users u
WHERE u.Role = N'Student' AND NOT EXISTS (SELECT 1 FROM dbo.Enrollments e WHERE e.StudentId = u.Id);
GO

-- أي حساب لسه بكلمة مرور نصية؟ (لازم صفر: كل الهاشات بتبدأ بـPBKDF2$)
SELECT COUNT(*) AS PlainTextOrMissingHash
FROM dbo.Users WHERE PasswordHash NOT LIKE N'PBKDF2$%';
GO
