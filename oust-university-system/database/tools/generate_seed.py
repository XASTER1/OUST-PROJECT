#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
generate_seed.py — مولّد بيانات التأسيس (Seed) لمشروع OUST.

المصدر الوحيد للحقيقة هو كتالوج المقررات في الواجهة:
    frontend/js/demo-data.js  (CATALOG / PREREQ / STAFF_NAMES / FIRST_NAMES / FAMILY_NAMES)

المولّد بيطلّع:
    backend/src/Oust.Api/Data/SeedCatalog.cs   كتالوج C# يستخدمه DbSeeder
    database/02_reference_seed.sql             كليات/فرق/مقررات/مكوّنات/هيئة/سكاشن/رومات
    database/03_accounts_seed.sql              7200 حساب طالب + تسجيلات + درجات

التشغيل:  python3 database/tools/generate_seed.py
"""
import hashlib
import hmac
import os
import re

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
SRC = os.path.join(ROOT, "frontend", "js", "demo-data.js")

SEMESTER = "خريف 2026"
STUDENTS_PER_LEVEL = 450
STUDENT_PASSWORD = "Oust@2026"
DOCTOR_PASSWORD = "Doctor@2026"
TA_PASSWORD = "Ta@2026"
ADMIN_PASSWORD = "Admin@2026"
PBKDF2_ITERATIONS = 100_000

FACULTIES = [
    ("ENG", "كلية الهندسة", "Faculty of Engineering"),
    ("CS", "كلية الحاسبات والمعلومات", "Faculty of Computers & Information"),
    ("BUS", "كلية الأعمال", "Faculty of Business"),
    ("PHR", "كلية الصيدلة", "Faculty of Pharmacy"),
]
LEVEL_NAMES = ["الفرقة الأولى", "الفرقة الثانية", "الفرقة الثالثة", "الفرقة الرابعة"]
DAYS = ["الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس"]
SLOTS = [("08:00", "09:30"), ("09:30", "11:00"), ("11:00", "12:30"), ("12:30", "14:00"), ("14:00", "15:30")]
COMPONENTS = [("الكويزات وأعمال السنة", 10, 10), ("العملي / المشروع", 10, 10), ("الميدتيرم", 20, 20), ("الامتحان النهائي", 60, 60)]


# ------------------------------------------------------------------ قراءة المصدر
def parse_source(path):
    src = open(path, encoding="utf-8").read()

    cat_start = src.index("var CATALOG = {")
    cat_end = src.index("\n  };", cat_start)
    cat_txt = src[cat_start:cat_end]
    row_re = re.compile(r"\[\s*'([A-Z]{2,4}\d{3})'\s*,\s*'([^']*)'\s*,\s*(\d+)\s*,\s*'([^']*)'\s*\]")
    faculty = level = None
    courses = []
    for line in cat_txt.splitlines():
        m = re.match(r"\s{4}([A-Z]{2,4}):\s*\{", line)
        if m:
            faculty = m.group(1)
            continue
        m = re.match(r"\s{6}(\d):\s*\[", line)
        if m:
            level = int(m.group(1))
            continue
        for mm in row_re.finditer(line):
            courses.append({
                "faculty": faculty, "level": level, "code": mm.group(1),
                "name": mm.group(2), "hours": int(mm.group(3)), "topics": mm.group(4),
            })

    pre_start = src.index("var PREREQ = {")
    pre_end = src.index("\n  };", pre_start)
    prereq = dict(re.findall(r"([A-Z]{2,4}\d{3}):\s*'([A-Z]{2,4}\d{3})'", src[pre_start:pre_end]))

    st_start = src.index("var STAFF_NAMES = {")
    st_end = src.index("\n  };", st_start)
    staff = {}
    for line in src[st_start:st_end].splitlines():
        m = re.match(r"\s*([A-Z]{2,4}):\s*\{\s*doctors:\s*\[([^\]]*)\],\s*tas:\s*\[([^\]]*)\]\s*\}", line)
        if m:
            staff[m.group(1)] = {
                "doctors": re.findall(r"'([^']*)'", m.group(2)),
                "tas": re.findall(r"'([^']*)'", m.group(3)),
            }

    fn_start = src.index("var FIRST_NAMES = [")
    first = re.findall(r"'([^']*)'", src[fn_start:src.index("];", fn_start)])
    fm_start = src.index("var FAMILY_NAMES = [")
    family = re.findall(r"'([^']*)'", src[fm_start:src.index("];", fm_start)])

    for c in courses:
        c["prereq"] = prereq.get(c["code"], "")
    return courses, staff, first, family


# --------------------------------------------------------------- هاش كلمة المرور
def pbkdf2_hash(password, salt_text):
    """نفس تنسيق PasswordService في الباك إند: PBKDF2$iterations$salt$key (SHA-256)."""
    salt = hashlib.sha256(salt_text.encode("utf-8")).digest()[:16]
    key = hashlib.pbkdf2_hmac("sha256", password.encode("utf-8"), salt, PBKDF2_ITERATIONS, dklen=32)
    import base64
    return "PBKDF2$%d$%s$%s" % (PBKDF2_ITERATIONS,
                                base64.b64encode(salt).decode(),
                                base64.b64encode(key).decode())


def self_check():
    """يتأكد إن خوارزمية PBKDF2 متوافقة مع المتجه المعروف (RFC 6070 بأساس SHA-256)."""
    import binascii
    dk = hashlib.pbkdf2_hmac("sha256", b"password", b"salt", 1, dklen=32)
    assert binascii.hexlify(dk).decode() == "120fb6cffcf8b32c43e7225256c4f837a86548c92ccc35480805987cb70be17b", "PBKDF2 mismatch"
    assert hmac.compare_digest(dk, hashlib.pbkdf2_hmac("sha256", b"password", b"salt", 1, 32))


def cs_str(value):
    return '"' + value.replace("\\", "\\\\").replace('"', '\\"') + '"'


def sql_str(value):
    if value is None or value == "":
        return "NULL"
    return "N'" + value.replace("'", "''") + "'"


# ------------------------------------------------------------------ C# كتالوج
def write_seed_catalog(courses, staff, first, family, out_path):
    lines = []
    a = lines.append
    a("// <auto-generated>")
    a("//   تم توليد الملف بواسطة database/tools/generate_seed.py من كتالوج frontend/js/demo-data.js.")
    a("//   لا تعدّله يدويًا: عدّل الكتالوج في الواجهة ثم أعد تشغيل المولّد.")
    a("// </auto-generated>")
    a("namespace Oust.Api.Data;")
    a("")
    a("public sealed record CourseSeed(string Code, string NameAr, int CreditHours, string Topics, string PrerequisiteCode);")
    a("public sealed record LevelSeed(int Number, string NameAr, CourseSeed[] Courses);")
    a("public sealed record FacultySeed(string Code, string NameAr, string NameEn, LevelSeed[] Levels);")
    a("public sealed record StaffSeed(string FacultyCode, string Role, string Username, string FullName, string Password);")
    a("")
    a("public static class SeedCatalog")
    a("{")
    a("    public const string Semester = %s;" % cs_str(SEMESTER))
    a("    public const int StudentsPerLevel = %d;" % STUDENTS_PER_LEVEL)
    a("    public const string StudentPassword = %s;" % cs_str(STUDENT_PASSWORD))
    a("    public const string DoctorPassword = %s;" % cs_str(DOCTOR_PASSWORD))
    a("    public const string TaPassword = %s;" % cs_str(TA_PASSWORD))
    a("    public const string AdminUsername = \"admin\";")
    a("    public const string AdminPassword = %s;" % cs_str(ADMIN_PASSWORD))
    a("    public const string AdminFullName = \"إدارة النظام\";")
    a("")
    a("    public static readonly string[] FirstNames = new[]")
    a("    {")
    for i in range(0, len(first), 6):
        a("        " + ", ".join(cs_str(x) for x in first[i:i + 6]) + ",")
    a("    };")
    a("")
    a("    public static readonly string[] FamilyNames = new[]")
    a("    {")
    for i in range(0, len(family), 6):
        a("        " + ", ".join(cs_str(x) for x in family[i:i + 6]) + ",")
    a("    };")
    a("")
    a("    public static readonly FacultySeed[] Faculties = new[]")
    a("    {")
    for code, name_ar, name_en in FACULTIES:
        a("        new FacultySeed(%s, %s, %s, new[]" % (cs_str(code), cs_str(name_ar), cs_str(name_en)))
        a("        {")
        for lvl in range(1, 5):
            a("            new LevelSeed(%d, %s, new[]" % (lvl, cs_str(LEVEL_NAMES[lvl - 1])))
            a("            {")
            for c in [x for x in courses if x["faculty"] == code and x["level"] == lvl]:
                a("                new CourseSeed(%s, %s, %d, %s, %s)," % (
                    cs_str(c["code"]), cs_str(c["name"]), c["hours"], cs_str(c["topics"]), cs_str(c["prereq"])))
            a("            }),")
        a("        }),")
    a("    };")
    a("")
    a("    public static readonly StaffSeed[] Staff = new[]")
    a("    {")
    for code, _, _ in FACULTIES:
        s = staff.get(code, {"doctors": [], "tas": []})
        for i, name in enumerate(s["doctors"], start=1):
            a("        new StaffSeed(%s, \"Doctor\", %s, %s, %s)," % (
                cs_str(code), cs_str("DR-%s-%02d" % (code, i)), cs_str(name), cs_str(DOCTOR_PASSWORD)))
        for i, name in enumerate(s["tas"], start=1):
            a("        new StaffSeed(%s, \"Ta\", %s, %s, %s)," % (
                cs_str(code), cs_str("TA-%s-%02d" % (code, i)), cs_str(name), cs_str(TA_PASSWORD)))
    a("    };")
    a("}")
    a("")
    open(out_path, "w", encoding="utf-8").write("\n".join(lines))
    return len(lines)


# ------------------------------------------------------------------ SQL تأسيس
def write_reference_sql(courses, staff, first, family, out_path):
    out = []
    a = out.append
    a("-- =====================================================================")
    a("-- 02_reference_seed.sql — بيانات التأسيس المرجعية (مولّدة آليًا)")
    a("-- المولّد: database/tools/generate_seed.py  |  المصدر: frontend/js/demo-data.js")
    a("-- شغّل 01_schema.sql الأول، وبعدها 02 ثم 03.")
    a("-- =====================================================================")
    a("SET NOCOUNT ON;")
    a("GO")
    a("")
    a("-- الكليات")
    for code, name_ar, name_en in FACULTIES:
        a("INSERT INTO Faculties (Code, NameAr, NameEn) VALUES (%s, %s, %s);" % (
            sql_str(code), sql_str(name_ar), sql_str(name_en)))
    a("GO")
    a("")
    a("-- الفرق (4 لكل كلية)")
    for code, _, _ in FACULTIES:
        for lvl in range(1, 5):
            a("INSERT INTO Levels (FacultyId, Number, NameAr) SELECT Id, %d, %s FROM Faculties WHERE Code = %s;" % (
                lvl, sql_str(LEVEL_NAMES[lvl - 1]), sql_str(code)))
    a("GO")
    a("")
    a("-- المقررات")
    for c in courses:
        a("INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)")
        a("SELECT %s, %s, %d, Id, %d, %s, %s, %s FROM Faculties WHERE Code = %s;" % (
            sql_str(c["code"]), sql_str(c["name"]), c["hours"], c["level"],
            sql_str("يغطي المقرر: " + "، ".join(c["topics"].split("|")) + "."),
            sql_str(c["topics"]), sql_str(c["prereq"]), sql_str(c["faculty"])))
    a("GO")
    a("")
    a("-- مكوّنات الدرجات (نفس التوزيع لكل مقرر: 10 + 10 + 20 + 60 = 100)")
    for name, weight, max_score in COMPONENTS:
        a("INSERT INTO GradeComponents (CourseId, Name, Weight, MaxScore) SELECT Id, %s, %d, %d FROM Courses;" % (
            sql_str(name), weight, max_score))
    a("GO")
    a("")
    a("-- الهيئة المعاونة (دكاترة ومعيدين) — كلمات المرور مخزّنة كـPBKDF2-SHA256")
    a("-- كل صف: كود، اسم، كلية، دور، هاش")
    for code, _, _ in FACULTIES:
        s = staff.get(code, {"doctors": [], "tas": []})
        for i, name in enumerate(s["doctors"], start=1):
            uname = "DR-%s-%02d" % (code, i)
            a("INSERT INTO Users (Username, FullName, Email, PasswordHash, Role, FacultyId, LevelId, MustChangePassword, IsActive, CreatedAt, Gpa)")
            a("SELECT %s, %s, %s, %s, 'Doctor', f.Id, NULL, 0, 1, SYSUTCDATETIME(), 0 FROM Faculties f WHERE f.Code = %s;" % (
                sql_str(uname), sql_str(name), sql_str("dr.%s%d@oust.edu.eg" % (code.lower(), i)),
                sql_str(pbkdf2_hash(DOCTOR_PASSWORD, uname)), sql_str(code)))
        for i, name in enumerate(s["tas"], start=1):
            uname = "TA-%s-%02d" % (code, i)
            a("INSERT INTO Users (Username, FullName, Email, PasswordHash, Role, FacultyId, LevelId, MustChangePassword, IsActive, CreatedAt, Gpa)")
            a("SELECT %s, %s, %s, %s, 'Ta', f.Id, NULL, 0, 1, SYSUTCDATETIME(), 0 FROM Faculties f WHERE f.Code = %s;" % (
                sql_str(uname), sql_str(name), sql_str("ta.%s%d@oust.edu.eg" % (code.lower(), i)),
                sql_str(pbkdf2_hash(TA_PASSWORD, uname)), sql_str(code)))
    a("GO")
    a("")
    a("-- حساب الإدارة")
    a("INSERT INTO Users (Username, FullName, Email, PasswordHash, Role, FacultyId, LevelId, MustChangePassword, IsActive, CreatedAt, Gpa)")
    a("VALUES (%s, %s, %s, %s, 'Admin', NULL, NULL, 0, 1, SYSUTCDATETIME(), 0);" % (
        sql_str("admin"), sql_str("إدارة النظام"), sql_str("admin@oust.edu.eg"), sql_str(pbkdf2_hash(ADMIN_PASSWORD, "admin"))))
    a("GO")
    a("")
    a("-- السكاشن (سكشنان لكل مقرر، بأوقات وقاعات ثابتة قابلة للتكرار)")
    idx = 0
    for c in courses:
        for k in range(2):
            day = DAYS[(idx * 2 + k) % len(DAYS)]
            slot = SLOTS[(idx + k) % len(SLOTS)]
            room = "قاعة %s-%d" % (c["faculty"], 100 + (idx % 20) * 10 + k)
            doc_i = k + 1
            a("INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)")
            a("SELECT c.Id, d.Id, t.Id, %s, %s, %s, %s, 60 FROM Courses c"
              " JOIN Users d ON d.Username = %s JOIN Users t ON t.Username = %s WHERE c.Code = %s;" % (
                  sql_str(day), sql_str(slot[0]), sql_str(slot[1]), sql_str(room),
                  sql_str("DR-%s-%02d" % (c["faculty"], doc_i)),
                  sql_str("TA-%s-%02d" % (c["faculty"], (k % 2) + 1)), sql_str(c["code"])))
        idx += 1
    a("GO")
    a("")
    a("-- رومات الشات: روم لكل كلية + روم لكل فرقة")
    for code, name_ar, _ in FACULTIES:
        a("INSERT INTO ChatRooms (Name, Type, FacultyId, LevelId, Description)")
        a("SELECT %s, 'Faculty', f.Id, NULL, %s FROM Faculties f WHERE f.Code = %s;" % (
            sql_str(name_ar + " — روم الكلية"), sql_str("روم عام لكل طلاب وهيئة تدريس " + name_ar), sql_str(code)))
        for lvl in range(1, 5):
            a("INSERT INTO ChatRooms (Name, Type, FacultyId, LevelId, Description)")
            a("SELECT %s, 'Level', f.Id, l.Id, %s FROM Faculties f JOIN Levels l ON l.FacultyId = f.Id "
              "WHERE f.Code = %s AND l.Number = %d;" % (
                  sql_str(LEVEL_NAMES[lvl - 1] + " — " + name_ar),
                  sql_str("روم " + LEVEL_NAMES[lvl - 1] + " — " + name_ar), sql_str(code), lvl))
    a("GO")
    a("")
    a("PRINT '02_reference_seed.sql: done';")
    a("")
    open(out_path, "w", encoding="utf-8").write("\n".join(out))
    return len(out)


# ------------------------------------------------------------------ SQL الحسابات
def write_accounts_sql(first, family, out_path):
    out = []
    a = out.append
    a("-- =====================================================================")
    a("-- 03_accounts_seed.sql — 7200 حساب طالب (450 × 4 فرق × 4 كليات) + تسجيلات + درجات")
    a("-- مولّد آليًا بواسطة database/tools/generate_seed.py")
    a("-- كلمة مرور مؤقتة لكل طالب على حدة: Oust@ + آخر 4 من كوده (MustChangePassword = 1)")
    a("-- =====================================================================")
    a("SET NOCOUNT ON;")
    a("GO")
    a("")
    a("-- جدول أسماء مؤقت لتوليد أسماء عربية متنوعة بدون كتابة 7200 اسم يدويًا")
    a("CREATE TABLE #First (i INT IDENTITY(0,1) PRIMARY KEY, v NVARCHAR(60) NOT NULL);")
    a("INSERT INTO #First (v) VALUES")
    a("    " + ",\n    ".join("(N'" + n + "')" for n in first) + ";")
    a("CREATE TABLE #Family (i INT IDENTITY(0,1) PRIMARY KEY, v NVARCHAR(60) NOT NULL);")
    a("INSERT INTO #Family (v) VALUES")
    a("    " + ",\n    ".join("(N'" + n + "')" for n in family) + ";")
    a("")
    a("DECLARE @count_first INT = (SELECT COUNT(*) FROM #First);")
    a("DECLARE @count_family INT = (SELECT COUNT(*) FROM #Family);")
    a("")
    a("-- توليد الطلاب: كود = <كود الكلية>-<الفرقة>-<0001..0450>")
    a(";WITH nums AS (")
    a("    SELECT TOP (%d) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n" % STUDENTS_PER_LEVEL)
    a("    FROM sys.all_objects a CROSS JOIN sys.all_objects b")
    a(")")
    a(";WITH raw AS (")
    a("    SELECT f.Id AS FacultyId, l.Id AS LevelId, l.Number, nums.n,")
    a("           f.Code + '-' + CAST(l.Number AS NVARCHAR(2)) + '-' + RIGHT('0000' + CAST(nums.n AS NVARCHAR(4)), 4) AS Username")
    a("    FROM nums CROSS JOIN Levels l JOIN Faculties f ON f.Id = l.FacultyId")
    a(")")
    a("INSERT INTO Users (Username, FullName, Email, PasswordHash, Role, FacultyId, LevelId, MustChangePassword, IsActive, CreatedAt, Gpa)")
    a("SELECT")
    a("    r.Username,")
    a("    (SELECT v FROM #First WHERE i = ((r.LevelId * 37 + r.n * 13) %% @count_first)) + N' ' +")
    a("    (SELECT v FROM #Family WHERE i = ((r.LevelId * 17 + r.n * 7) %% @count_family)) + N' ' +")
    a("    (SELECT v FROM #Family WHERE i = ((r.LevelId * 29 + r.n * 11) %% @count_family)),")
    a("    LOWER(r.Username) + '@student.oust.edu.eg',")
    a("    -- كلمة مرور مؤقتة خاصة بكل طالب: Oust@ + آخر 4 حروف من الكود (الـAPI بيرقّيها لـPBKDF2 أول دخول)")
    a("    N'TEMP$' + r.Username, 'Student', r.FacultyId, r.LevelId, 1, 1, SYSUTCDATETIME(),")
    a("    CAST(1.90 + ((r.LevelId * 13 + r.n * 29) %% 220) / 100.0 AS FLOAT)")
    a("FROM raw r;")
    a("GO")
    a("")
    a("-- تسجيل كل طالب في السكشن الأول لكل مقررات فرقته")
    a("INSERT INTO Enrollments (StudentId, SectionId, CourseId, Semester, Status, CreatedAt)")
    a("SELECT u.Id, sec.Id, c.Id, %s, 'Enrolled', SYSUTCDATETIME()" % sql_str(SEMESTER))
    a("FROM Users u")
    a("JOIN Levels l ON l.Id = u.LevelId")
    a("JOIN Courses c ON c.FacultyId = u.FacultyId AND c.LevelNumber = l.Number")
    a("CROSS APPLY (SELECT TOP 1 s.Id FROM Sections s WHERE s.CourseId = c.Id ORDER BY s.Id) sec")
    a("WHERE u.Role = 'Student';")
    a("GO")
    a("")
    a("-- درجات تأسيسية ثابتة لكل مكوّن (52%..97% من الدرجة العظمى) — قابلة للتعديل من شاشة الدكتور")
    a("INSERT INTO GradeEntries (EnrollmentId, ComponentId, Score, EnteredById, EnteredAt)")
    a("SELECT e.Id, gc.Id,")
    a("       CAST((52 + (ABS(CHECKSUM(e.Id * 7919 + gc.Id * 104729)) %% 46)) * gc.MaxScore / 100.0 AS DECIMAL(6,2)),")
    a("       NULL, SYSUTCDATETIME()")
    a("FROM Enrollments e JOIN GradeComponents gc ON gc.CourseId = e.CourseId;")
    a("GO")
    a("")
    a("DROP TABLE #First;")
    a("DROP TABLE #Family;")
    a("GO")
    a("")
    a("PRINT '03_accounts_seed.sql: done';")
    a("")
    open(out_path, "w", encoding="utf-8").write("\n".join(out))
    return len(out)


def main():
    self_check()
    courses, staff, first, family = parse_source(SRC)
    assert len(courses) == 80, "expected 80 courses, got %d" % len(courses)

    p1 = os.path.join(ROOT, "backend", "src", "Oust.Api", "Data", "SeedCatalog.cs")
    p2 = os.path.join(ROOT, "database", "02_reference_seed.sql")
    p3 = os.path.join(ROOT, "database", "03_accounts_seed.sql")
    print("SeedCatalog.cs      %4d lines -> %s" % (write_seed_catalog(courses, staff, first, family, p1), p1))
    print("02_reference_seed   %4d lines -> %s" % (write_reference_sql(courses, staff, first, family, p2), p2))
    print("03_accounts_seed    %4d lines -> %s" % (write_accounts_sql(first, family, p3), p3))
    print("students to create: %d" % (4 * 4 * STUDENTS_PER_LEVEL))


if __name__ == "__main__":
    main()
