using Oust.Api.Models;

namespace Oust.Api.Data.Excel;

/// <summary>
/// خريطة الكيانات → شيتات الملف. كل عمود هنا بيطابق هيدر في الشيت،
/// فالملف يفضل مقروء بالإيد وآلات Excel Table بتفضل شغالة.
/// </summary>
public static class ExcelEntityMap
{
    public static SheetSpec<Faculty> Faculties() => new SheetSpec<Faculty>("Faculties", "tblFaculties", "Id", e => e.Id, (e, v) => e.Id = v)
        .Col("Id", e => CellValues.Text(e.Id), (e, v) => e.Id = CellValues.Int(v))
        .Col("Code", e => e.Code, (e, v) => e.Code = v ?? "")
        .Col("NameAr", e => e.NameAr, (e, v) => e.NameAr = v ?? "")
        .Col("NameEn", e => e.NameEn, (e, v) => e.NameEn = v ?? "");

    public static SheetSpec<Level> Levels() => new SheetSpec<Level>("Levels", "tblLevels", "Id", e => e.Id, (e, v) => e.Id = v)
        .Col("Id", e => CellValues.Text(e.Id), (e, v) => e.Id = CellValues.Int(v))
        .Col("FacultyId", e => CellValues.Text(e.FacultyId), (e, v) => e.FacultyId = CellValues.Int(v))
        .Col("Number", e => CellValues.Text(e.Number), (e, v) => e.Number = CellValues.Int(v))
        .Col("NameAr", e => e.NameAr, (e, v) => e.NameAr = v ?? "");

    public static SheetSpec<AppUser> Users() => new SheetSpec<AppUser>("Users", "tblUsers", "Id", e => e.Id, (e, v) => e.Id = v)
        .Col("Id", e => CellValues.Text(e.Id), (e, v) => e.Id = CellValues.Int(v))
        .Col("Username", e => e.Username, (e, v) => e.Username = v ?? "")
        .Col("FullName", e => e.FullName, (e, v) => e.FullName = v ?? "")
        .Col("Email", e => e.Email, (e, v) => e.Email = v ?? "")
        .Col("PasswordHash", e => e.PasswordHash, (e, v) => e.PasswordHash = v ?? "")
        // عمود للعرض بس: أول كلمة مرور للديمو عشان تقدر تفتح أي حساب وتجرب تدخل.
        // لازم يتفرّغ قبل أي استخدام حقيقي — الاعتماد الفعلي على PasswordHash (PBKDF2).
        .Col("InitialPassword", e => Oust.Api.Services.TempPasswordPolicy.DemoPasswordFor(e.Role.ToString(), e.Username),
            (e, v) => { })
        .Col("Role", e => e.Role.ToString(), (e, v) => e.Role = CellValues.Enum(v, UserRole.Student))
        .Col("FacultyId", e => CellValues.Text(e.FacultyId), (e, v) => e.FacultyId = CellValues.IntOrNull(v))
        .Col("LevelId", e => CellValues.Text(e.LevelId), (e, v) => e.LevelId = CellValues.IntOrNull(v))
        .Col("MustChangePassword", e => CellValues.Text(e.MustChangePassword), (e, v) => e.MustChangePassword = CellValues.Bool(v))
        .Col("IsActive", e => CellValues.Text(e.IsActive), (e, v) => e.IsActive = CellValues.Bool(v))
        .Col("CreatedAt", e => CellValues.Text(e.CreatedAt), (e, v) => e.CreatedAt = CellValues.Date(v, DateTime.UtcNow))
        .Col("Gpa", e => CellValues.Text(e.Gpa), (e, v) => e.Gpa = CellValues.Double(v));

    public static SheetSpec<Course> Courses() => new SheetSpec<Course>("Courses", "tblCourses", "Id", e => e.Id, (e, v) => e.Id = v)
        .Col("Id", e => CellValues.Text(e.Id), (e, v) => e.Id = CellValues.Int(v))
        .Col("Code", e => e.Code, (e, v) => e.Code = v ?? "")
        .Col("NameAr", e => e.NameAr, (e, v) => e.NameAr = v ?? "")
        .Col("CreditHours", e => CellValues.Text(e.CreditHours), (e, v) => e.CreditHours = CellValues.Int(v))
        .Col("FacultyId", e => CellValues.Text(e.FacultyId), (e, v) => e.FacultyId = CellValues.Int(v))
        .Col("LevelNumber", e => CellValues.Text(e.LevelNumber), (e, v) => e.LevelNumber = CellValues.Int(v))
        .Col("Description", e => e.Description, (e, v) => e.Description = v ?? "")
        .Col("Topics", e => e.Topics, (e, v) => e.Topics = v ?? "")
        .Col("PrerequisiteCode", e => e.PrerequisiteCode, (e, v) => e.PrerequisiteCode = v ?? "");

    public static SheetSpec<GradeComponent> GradeComponents() => new SheetSpec<GradeComponent>("GradeComponents", "tblGradeComponents", "Id", e => e.Id, (e, v) => e.Id = v)
        .Col("Id", e => CellValues.Text(e.Id), (e, v) => e.Id = CellValues.Int(v))
        .Col("CourseId", e => CellValues.Text(e.CourseId), (e, v) => e.CourseId = CellValues.Int(v))
        .Col("Name", e => e.Name, (e, v) => e.Name = v ?? "")
        .Col("Weight", e => CellValues.Text(e.Weight), (e, v) => e.Weight = CellValues.Decimal(v))
        .Col("MaxScore", e => CellValues.Text(e.MaxScore), (e, v) => e.MaxScore = CellValues.Decimal(v));

    public static SheetSpec<Lecture> Lectures() => new SheetSpec<Lecture>("Lectures", "tblLectures", "Id", e => e.Id, (e, v) => e.Id = v)
        .Col("Id", e => CellValues.Text(e.Id), (e, v) => e.Id = CellValues.Int(v))
        .Col("CourseId", e => CellValues.Text(e.CourseId), (e, v) => e.CourseId = CellValues.Int(v))
        .Col("DoctorId", e => CellValues.Text(e.DoctorId), (e, v) => e.DoctorId = CellValues.Int(v))
        .Col("Day", e => e.Day, (e, v) => e.Day = v ?? "")
        .Col("StartTime", e => e.StartTime, (e, v) => e.StartTime = v ?? "")
        .Col("EndTime", e => e.EndTime, (e, v) => e.EndTime = v ?? "")
        .Col("Room", e => e.Room, (e, v) => e.Room = v ?? "")
        .Col("Capacity", e => CellValues.Text(e.Capacity), (e, v) => e.Capacity = CellValues.Int(v));

    public static SheetSpec<Section> Sections() => new SheetSpec<Section>("Sections", "tblSections", "Id", e => e.Id, (e, v) => e.Id = v)
        .Col("Id", e => CellValues.Text(e.Id), (e, v) => e.Id = CellValues.Int(v))
        .Col("CourseId", e => CellValues.Text(e.CourseId), (e, v) => e.CourseId = CellValues.Int(v))
        .Col("LectureId", e => CellValues.Text(e.LectureId), (e, v) => e.LectureId = CellValues.Int(v))
        .Col("TaId", e => CellValues.Text(e.TaId), (e, v) => e.TaId = CellValues.Int(v))
        .Col("Day", e => e.Day, (e, v) => e.Day = v ?? "")
        .Col("StartTime", e => e.StartTime, (e, v) => e.StartTime = v ?? "")
        .Col("EndTime", e => e.EndTime, (e, v) => e.EndTime = v ?? "")
        .Col("Room", e => e.Room, (e, v) => e.Room = v ?? "")
        .Col("Capacity", e => CellValues.Text(e.Capacity), (e, v) => e.Capacity = CellValues.Int(v));

    public static SheetSpec<Enrollment> Enrollments() => new SheetSpec<Enrollment>("Enrollments", "tblEnrollments", "Id", e => e.Id, (e, v) => e.Id = v)
        .Col("Id", e => CellValues.Text(e.Id), (e, v) => e.Id = CellValues.Int(v))
        .Col("StudentId", e => CellValues.Text(e.StudentId), (e, v) => e.StudentId = CellValues.Int(v))
        .Col("SectionId", e => CellValues.Text(e.SectionId), (e, v) => e.SectionId = CellValues.Int(v))
        .Col("CourseId", e => CellValues.Text(e.CourseId), (e, v) => e.CourseId = CellValues.Int(v))
        .Col("Semester", e => e.Semester, (e, v) => e.Semester = v ?? "")
        .Col("Status", e => e.Status.ToString(), (e, v) => e.Status = CellValues.Enum(v, EnrollmentStatus.Enrolled))
        .Col("CreatedAt", e => CellValues.Text(e.CreatedAt), (e, v) => e.CreatedAt = CellValues.Date(v, DateTime.UtcNow));

    public static SheetSpec<GradeEntry> GradeEntries() => new SheetSpec<GradeEntry>("GradeEntries", "tblGradeEntries", "Id", e => e.Id, (e, v) => e.Id = v)
        .Col("Id", e => CellValues.Text(e.Id), (e, v) => e.Id = CellValues.Int(v))
        .Col("EnrollmentId", e => CellValues.Text(e.EnrollmentId), (e, v) => e.EnrollmentId = CellValues.Int(v))
        .Col("ComponentId", e => CellValues.Text(e.ComponentId), (e, v) => e.ComponentId = CellValues.Int(v))
        .Col("Score", e => CellValues.Text(e.Score), (e, v) => e.Score = CellValues.DecimalOrNull(v))
        .Col("EnteredById", e => CellValues.Text(e.EnteredById), (e, v) => e.EnteredById = CellValues.IntOrNull(v))
        .Col("EnteredAt", e => CellValues.Text(e.EnteredAt), (e, v) => e.EnteredAt = CellValues.DateOrNull(v));

    public static SheetSpec<Attendance> Attendance() => new SheetSpec<Attendance>("Attendance", "tblAttendance", "Id", e => e.Id, (e, v) => e.Id = v)
        .Col("Id", e => CellValues.Text(e.Id), (e, v) => e.Id = CellValues.Int(v))
        .Col("StudentId", e => CellValues.Text(e.StudentId), (e, v) => e.StudentId = CellValues.Int(v))
        .Col("SectionId", e => CellValues.Text(e.SectionId), (e, v) => e.SectionId = CellValues.Int(v))
        .Col("Kind", e => e.Kind, (e, v) => e.Kind = string.IsNullOrWhiteSpace(v) ? "Section" : v)
        .Col("RefId", e => CellValues.Text(e.RefId), (e, v) => e.RefId = CellValues.Int(v))
        .Col("SessionDate", e => CellValues.Text(e.SessionDate), (e, v) => e.SessionDate = CellValues.Date(v, DateTime.UtcNow))
        // سطر الحضور اللي حالته فاضية في الملف ما يتحوّلش "حاضر" من نفسه.
        // الافتراضي هنا "غائب" (زي ما المولّد بيكتب)، وأي حالة مكتوبة صراحةً بتتقرأ زي ما هي.
        .Col("Status", e => e.Status.ToString(), (e, v) => e.Status = CellValues.Enum(v, AttendanceStatus.Absent))
        .Col("RecordedById", e => CellValues.Text(e.RecordedById), (e, v) => e.RecordedById = CellValues.IntOrNull(v))
        .Col("RecordedByRole", e => e.RecordedByRole, (e, v) => e.RecordedByRole = v ?? "")
        .Col("RecordedAt", e => CellValues.Text(e.RecordedAt), (e, v) => e.RecordedAt = CellValues.DateOrNull(v));

    public static SheetSpec<ChatRoom> ChatRooms() => new SheetSpec<ChatRoom>("ChatRooms", "tblChatRooms", "Id", e => e.Id, (e, v) => e.Id = v)
        .Col("Id", e => CellValues.Text(e.Id), (e, v) => e.Id = CellValues.Int(v))
        .Col("Name", e => e.Name, (e, v) => e.Name = v ?? "")
        .Col("Type", e => e.Type.ToString(), (e, v) => e.Type = CellValues.Enum(v, ChatRoomType.General))
        .Col("FacultyId", e => CellValues.Text(e.FacultyId), (e, v) => e.FacultyId = CellValues.IntOrNull(v))
        .Col("LevelId", e => CellValues.Text(e.LevelId), (e, v) => e.LevelId = CellValues.IntOrNull(v))
        .Col("Description", e => e.Description, (e, v) => e.Description = v ?? "");

    public static SheetSpec<ChatMessage> ChatMessages() => new SheetSpec<ChatMessage>("ChatMessages", "tblChatMessages", "Id", e => e.Id, (e, v) => e.Id = v)
        .Col("Id", e => CellValues.Text(e.Id), (e, v) => e.Id = CellValues.Int(v))
        .Col("RoomId", e => CellValues.Text(e.RoomId), (e, v) => e.RoomId = CellValues.Int(v))
        .Col("SenderId", e => CellValues.Text(e.SenderId), (e, v) => e.SenderId = CellValues.Int(v))
        .Col("Body", e => e.Body, (e, v) => e.Body = v ?? "")
        .Col("SentAt", e => CellValues.Text(e.SentAt), (e, v) => e.SentAt = CellValues.Date(v, DateTime.UtcNow));

    public static SheetSpec<Room> Rooms() => new SheetSpec<Room>("Rooms", "tblRooms", "Id", e => e.Id, (e, v) => e.Id = v)
        .Col("Id", e => CellValues.Text(e.Id), (e, v) => e.Id = CellValues.Int(v))
        .Col("Name", e => e.Name, (e, v) => e.Name = v ?? "")
        .Col("FacultyId", e => CellValues.Text(e.FacultyId), (e, v) => e.FacultyId = CellValues.IntOrNull(v))
        .Col("Capacity", e => CellValues.Text(e.Capacity), (e, v) => e.Capacity = CellValues.Int(v, 50));

    public static SheetSpec<Exam> Exams() => new SheetSpec<Exam>("Exams", "tblExams", "Id", e => e.Id, (e, v) => e.Id = v)
        .Col("Id", e => CellValues.Text(e.Id), (e, v) => e.Id = CellValues.Int(v))
        .Col("FacultyId", e => CellValues.Text(e.FacultyId), (e, v) => e.FacultyId = CellValues.Int(v))
        .Col("LevelNumber", e => CellValues.Text(e.LevelNumber), (e, v) => e.LevelNumber = CellValues.Int(v))
        .Col("Semester", e => e.Semester, (e, v) => e.Semester = string.IsNullOrWhiteSpace(v) ? "1" : v)
        .Col("CourseId", e => CellValues.Text(e.CourseId), (e, v) => e.CourseId = CellValues.Int(v))
        .Col("Type", e => e.Type.ToString(), (e, v) => e.Type = CellValues.Enum(v, ExamType.Final))
        .Col("ExamDate", e => CellValues.Text(e.ExamDate), (e, v) => e.ExamDate = CellValues.Date(v, DateTime.UtcNow))
        .Col("StartTime", e => e.StartTime, (e, v) => e.StartTime = string.IsNullOrWhiteSpace(v) ? "09:00" : v)
        .Col("EndTime", e => e.EndTime, (e, v) => e.EndTime = string.IsNullOrWhiteSpace(v) ? "11:00" : v)
        .Col("Room", e => e.Room, (e, v) => e.Room = v ?? "")
        .Col("CreatedAt", e => CellValues.Text(e.CreatedAt), (e, v) => e.CreatedAt = CellValues.Date(v, DateTime.UtcNow));

    public static SheetSpec<AcademicWarning> AcademicWarnings() => new SheetSpec<AcademicWarning>("AcademicWarnings", "tblAcademicWarnings", "Id", e => e.Id, (e, v) => e.Id = v)
        .Col("Id", e => CellValues.Text(e.Id), (e, v) => e.Id = CellValues.Int(v))
        .Col("StudentId", e => CellValues.Text(e.StudentId), (e, v) => e.StudentId = CellValues.Int(v))
        .Col("CourseCode", e => e.CourseCode, (e, v) => e.CourseCode = v ?? "")
        .Col("CourseName", e => e.CourseName, (e, v) => e.CourseName = v ?? "")
        .Col("Reason", e => e.Reason, (e, v) => e.Reason = string.IsNullOrWhiteSpace(v) ? "Attendance" : v)
        .Col("Note", e => e.Note, (e, v) => e.Note = v ?? "")
        .Col("CreatedById", e => CellValues.Text(e.CreatedById), (e, v) => e.CreatedById = CellValues.Int(v))
        .Col("CreatedByRole", e => e.CreatedByRole, (e, v) => e.CreatedByRole = v ?? "")
        .Col("CreatedAt", e => CellValues.Text(e.CreatedAt), (e, v) => e.CreatedAt = CellValues.Date(v, DateTime.UtcNow))
        .Col("SeenByStudent", e => CellValues.Text(e.SeenByStudent), (e, v) => e.SeenByStudent = CellValues.Bool(v));

    public static SheetSpec<StudentFee> StudentFees() => new SheetSpec<StudentFee>("StudentFees", "tblStudentFees", "Id", e => e.Id, (e, v) => e.Id = v)
        .Col("Id", e => CellValues.Text(e.Id), (e, v) => e.Id = CellValues.Int(v))
        .Col("StudentId", e => CellValues.Text(e.StudentId), (e, v) => e.StudentId = CellValues.Int(v))
        .Col("Status", e => e.Status, (e, v) => e.Status = string.IsNullOrWhiteSpace(v) ? "Paid" : v)
        .Col("UpdatedById", e => CellValues.Text(e.UpdatedById), (e, v) => e.UpdatedById = CellValues.Int(v))
        .Col("UpdatedAt", e => CellValues.Text(e.UpdatedAt), (e, v) => e.UpdatedAt = CellValues.Date(v, DateTime.UtcNow));

    public static SheetSpec<StudentNotice> StudentNotices() => new SheetSpec<StudentNotice>("StudentNotices", "tblStudentNotices", "Id", e => e.Id, (e, v) => e.Id = v)
        .Col("Id", e => CellValues.Text(e.Id), (e, v) => e.Id = CellValues.Int(v))
        .Col("StudentId", e => CellValues.Text(e.StudentId), (e, v) => e.StudentId = CellValues.Int(v))
        .Col("Kind", e => e.Kind, (e, v) => e.Kind = string.IsNullOrWhiteSpace(v) ? "Warning" : v)
        .Col("Title", e => e.Title, (e, v) => e.Title = v ?? "")
        .Col("Body", e => e.Body, (e, v) => e.Body = v ?? "")
        .Col("CreatedAt", e => CellValues.Text(e.CreatedAt), (e, v) => e.CreatedAt = CellValues.Date(v, DateTime.UtcNow))
        .Col("ReadAt", e => CellValues.Text(e.ReadAt), (e, v) => e.ReadAt = CellValues.DateOrNull(v));

    public static SheetSpec<DataLogEntry> Data() => new SheetSpec<DataLogEntry>("Data", "tblData", "LogId", e => e.Id, (e, v) => e.Id = v)
        .Col("LogId", e => CellValues.Text(e.Id), (e, v) => e.Id = CellValues.Int(v))
        .Col("EventAt", e => CellValues.Text(e.EventAt), (e, v) => e.EventAt = CellValues.Date(v, DateTime.UtcNow))
        .Col("TableName", e => e.TableName, (e, v) => e.TableName = v ?? "")
        .Col("RecordId", e => CellValues.Text(e.RecordId), (e, v) => e.RecordId = CellValues.Int(v))
        .Col("Action", e => e.Action, (e, v) => e.Action = v ?? "")
        .Col("FieldName", e => e.FieldName, (e, v) => e.FieldName = v ?? "")
        .Col("OldValue", e => e.OldValue, (e, v) => e.OldValue = v ?? "")
        .Col("NewValue", e => e.NewValue, (e, v) => e.NewValue = v ?? "")
        .Col("ActorUserId", e => CellValues.Text(e.ActorUserId), (e, v) => e.ActorUserId = CellValues.IntOrNull(v))
        .Col("ActorRole", e => e.ActorRole, (e, v) => e.ActorRole = v ?? "")
        .Col("Note", e => e.Note, (e, v) => e.Note = v ?? "");

    public static SheetSpec<LoginSession> LoginSessions() => new SheetSpec<LoginSession>("LoginSessions", "tblLoginSessions", "Id", e => e.Id, (e, v) => e.Id = v)
        .Col("Id", e => CellValues.Text(e.Id), (e, v) => e.Id = CellValues.Int(v))
        .Col("UserId", e => CellValues.Text(e.UserId), (e, v) => e.UserId = CellValues.Int(v))
        .Col("TokenJti", e => e.TokenJti, (e, v) => e.TokenJti = v ?? "")
        .Col("IssuedAt", e => CellValues.Text(e.IssuedAt), (e, v) => e.IssuedAt = CellValues.Date(v, DateTime.UtcNow))
        .Col("ExpiresAt", e => CellValues.Text(e.ExpiresAt), (e, v) => e.ExpiresAt = CellValues.Date(v, DateTime.UtcNow))
        .Col("RevokedAt", e => CellValues.Text(e.RevokedAt), (e, v) => e.RevokedAt = CellValues.DateOrNull(v))
        .Col("IpAddress", e => e.IpAddress, (e, v) => e.IpAddress = v ?? "")
        .Col("UserAgent", e => e.UserAgent, (e, v) => e.UserAgent = v ?? "")
        .Col("IsActive", e => CellValues.Text(e.IsActive), (e, v) => e.IsActive = CellValues.Bool(v));
}
