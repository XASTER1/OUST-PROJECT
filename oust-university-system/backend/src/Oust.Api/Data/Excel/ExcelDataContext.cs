using System.IO.Compression;
using System.Xml.Linq;
using ClosedXML.Excel;
using Oust.Api.Models;

namespace Oust.Api.Data.Excel;

/// <summary>
/// طبقة البيانات الجديدة: كل الجداول في الذاكرة، والمصدر الدائم هو ملف Excel واحد.
///
/// - عند التشغيل: الملف بيتقرأ مرة واحدة، وكل الجداول بتتحوّل لكيانات مربوطة ببعضها.
/// - أي Add/Remove بيعدّل الذاكرة فورًا.
/// - SaveChanges بيكتب الشيتات اللي اتغيّرت، وبيضيف سطر في شيت Data لكل إضافة/تعديل/حذف.
/// - الملف نفسه هو قاعدة البيانات: مفيش SQL Server ولا EF.
///
/// ملاحظة معمارية مقصودة: التخزين في الذاكرة بعملية واحدة (single process)،
/// فالحفظ متسلسل بقفل واحد. ده مناسب لنظام الكلية بحجمه الحالي، ومش مناسب لتشغيل
/// أكتر من نسخة من الـAPI على نفس الملف.
/// </summary>
public sealed class ExcelDataContext
{
    private readonly object _gate = new();
    private readonly ILogger _logger;
    private readonly ExcelEncryption _crypto;
    private readonly string _path;
    private XLWorkbook _workbook;
    // بصمة لكل سطر (hash) بدل نسخة كاملة من نص كل خلية.
    // النسخة القديمة كانت بتخزّن 163 ألف صف درجات كنصوص كاملة وبتتبني تاني بعد كل حفظ،
    // وده كان أكبر سبب لاستهلاك الذاكرة والـOutOfMemory.
    private Dictionary<string, Dictionary<int, ulong>> _snapshot = new();
    private bool _dirty;
    private int _pendingChanges;

    public ExcelDataContext(IConfiguration configuration, ILogger<ExcelDataContext> logger, ExcelEncryption crypto)
    {
        _logger = logger;
        _crypto = crypto;
        _path = ResolvePath(configuration["Excel:Path"] ?? "Data/OUST-University-System-DataStore.xlsx");

        _workbook = OpenOrCreate(_path);

        Faculties = Track(ExcelEntityMap.Faculties());
        Levels = Track(ExcelEntityMap.Levels());
        Users = Track(ExcelEntityMap.Users());
        Courses = Track(ExcelEntityMap.Courses());
        GradeComponents = Track(ExcelEntityMap.GradeComponents());
        Lectures = Track(ExcelEntityMap.Lectures());
        Sections = Track(ExcelEntityMap.Sections());
        Enrollments = Track(ExcelEntityMap.Enrollments());
        GradeEntries = Track(ExcelEntityMap.GradeEntries());
        ChatRooms = Track(ExcelEntityMap.ChatRooms());
        ChatMessages = Track(ExcelEntityMap.ChatMessages());
        Attendance = Track(ExcelEntityMap.Attendance());
        AcademicWarnings = Track(ExcelEntityMap.AcademicWarnings());
        StudentFees = Track(ExcelEntityMap.StudentFees());
        StudentNotices = Track(ExcelEntityMap.StudentNotices());
        Exams = Track(ExcelEntityMap.Exams());
        Rooms = Track(ExcelEntityMap.Rooms());
        Data = Track(ExcelEntityMap.Data());
        LoginSessions = Track(ExcelEntityMap.LoginSessions());

        LoadAll();
        CaptureExtraSheets();
        WireGraph();
        TakeSnapshot();
    }

    public ExcelTable<Faculty> Faculties { get; }
    public ExcelTable<Level> Levels { get; }
    public ExcelTable<AppUser> Users { get; }
    public ExcelTable<Course> Courses { get; }
    public ExcelTable<GradeComponent> GradeComponents { get; }
    public ExcelTable<Lecture> Lectures { get; }
    public ExcelTable<Section> Sections { get; }
    public ExcelTable<Enrollment> Enrollments { get; }
    public ExcelTable<GradeEntry> GradeEntries { get; }
    public ExcelTable<ChatRoom> ChatRooms { get; }
    public ExcelTable<ChatMessage> ChatMessages { get; }
    public ExcelTable<Attendance> Attendance { get; }
    public ExcelTable<AcademicWarning> AcademicWarnings { get; }
    public ExcelTable<StudentFee> StudentFees { get; }
    public ExcelTable<StudentNotice> StudentNotices { get; }
    public ExcelTable<Exam> Exams { get; }
    public ExcelTable<Room> Rooms { get; }
    public ExcelTable<DataLogEntry> Data { get; }
    public ExcelTable<LoginSession> LoginSessions { get; }

    public string FilePath => _path;

    /// <summary>مين بيعمل التغيير — بيتحدد من التوكن في كل طلب، وبيتكتب في سجل Data.</summary>
    public int? ActorUserId { get; set; }
    public string ActorRole { get; set; } = "System";

    /// <summary>وقت التهيئة الأولية بنكتب سطر واحد بس في السجل بدل آلاف السطور.</summary>
    public bool SuppressLog { get; set; }

    /// <summary>وقت التهيئة الأولية بنوقف الحفظ التلقائي عشان مايكتبش نص بيانات.</summary>
    public bool AutoSavePaused { get; set; }

    /// <summary>آخر مرة اتحفظ فيها الملف فعليًا على القرص (UTC). null يعني مفيش حفظ ناجح من بداية التشغيل.</summary>
    public DateTime? LastSavedAt { get; private set; }

    /// <summary>آخر خطأ حفظ. لو مليان، معناها إن التغييرات في الذاكرة بس ومش على القرص.</summary>
    public string? LastSaveError { get; private set; }

    /// <summary>عدد التغييرات اللي لسه محتاجة حفظ.</summary>
    public int PendingChanges => _pendingChanges;

    /// <summary>لو true، التسجيل في شيت Data بيرجع شغال بعد أول حفظ (مستخدم في التهيئة الأولية).</summary>
    public bool ClearSuppressAfterFlush { get; set; }

    private ExcelTable<T> Track<T>(SheetSpec<T> spec) where T : class, new()
    {
        var table = new ExcelTable<T>(spec);
        table.OnAdded = OnAdded;
        return table;
    }

    // ------------------------------- التحميل -------------------------------

    private static string ResolvePath(string configured)
    {
        if (Path.IsPathRooted(configured)) return configured;

        // الأفضلية لمجلد المشروع (content root) عشان الملف اللي بيتعدّل هو نفسه اللي في الريبو،
        // وبعده مجلد التشغيل لو المشروع اتنشر لوحده.
        var fromContentRoot = Path.Combine(Directory.GetCurrentDirectory(), configured);
        if (File.Exists(fromContentRoot)) return fromContentRoot;

        var fromBinary = Path.Combine(AppContext.BaseDirectory, configured);
        if (File.Exists(fromBinary)) return fromBinary;

        return fromContentRoot;
    }

    /// <summary>
    /// بنشيل تعريفات جداول Excel (ListObjects) من الملف بعد تحميله.
    /// الجداول دي زينة (فلتر وألوان) مش جزء من البيانات، لكن ClosedXML بيرمي
    /// ArgumentOutOfRangeException (Parameter 'id') وقت الحفظ لو نطاق أي جدول
    /// مابقاش مطابق للصفوف اللي التطبيق بيكتبها. الحفظ أهم من الفلتر.
    /// </summary>
    private void DropTables(XLWorkbook workbook)
    {
        var dropped = 0;
        foreach (var sheet in workbook.Worksheets)
        {
            var names = sheet.Tables.Select(t => t.Name).ToList();
            foreach (var name in names)
            {
                try { sheet.Tables.Remove(name); dropped++; }
                catch (Exception ex) { _logger.LogWarning(ex, "مش قادر أشيل الجدول {Table} من الشيت {Sheet}", name, sheet.Name); }
            }
        }
        if (dropped > 0) _logger.LogInformation("اتشال {Count} جدول Excel من الملف — البيانات نفسها زي ما هي", dropped);
    }

    /// <summary>
    /// إصلاح ذاتي: لو الملف فيه شيتين بنفس الاسم (حصل مرة بسبب حفظ الشيتات الزيادة)،
    /// ClosedXML بيرفض يفتح الملف خالص والتطبيق مش بيقوم. بنعيد تسمية المكرر
    /// بـ__dup قبل التحميل، والشيتات دي بتتشال عند أول حفظ (CaptureExtraSheets بتتجاهلها).
    /// </summary>
    private void RepairDuplicateSheetNames(string path)
    {
        try
        {
            using var zip = ZipFile.Open(path, ZipArchiveMode.Update);
            var entry = zip.GetEntry("xl/workbook.xml");
            if (entry == null) return;

            string xml;
            using (var reader = new StreamReader(entry.Open())) xml = reader.ReadToEnd();

            XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            var doc = XDocument.Parse(xml);
            var sheets = doc.Root?.Element(ns + "sheets")?.Elements(ns + "sheet").ToList();
            if (sheets == null || sheets.Count == 0) return;

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var renamed = 0;
            foreach (var sheet in sheets)
            {
                var name = sheet.Attribute("name")?.Value ?? string.Empty;
                if (seen.Add(name)) continue;
                var index = 2;
                var candidate = name + "__dup" + index;
                while (!seen.Add(candidate)) { index++; candidate = name + "__dup" + index; }
                sheet.SetAttributeValue("name", candidate);
                renamed++;
            }
            if (renamed == 0) return;

            entry.Delete();
            var replacement = zip.CreateEntry("xl/workbook.xml");
            using var writer = new StreamWriter(replacement.Open());
            writer.Write(doc.ToString(System.Xml.Linq.SaveOptions.DisableFormatting));
            _logger.LogWarning("الملف كان فيه {Count} شيت باسم مكرر — اتسمّوا __dup وهيتشالوا عند أول حفظ.", renamed);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "محاولة إصلاح أسماء الشيتات المكررة فشلت — هنحاول نفتح الملف زي ما هو.");
        }
    }

    private XLWorkbook OpenOrCreate(string path)
    {
        if (File.Exists(path))
        {
            _logger.LogInformation("تحميل قاعدة البيانات من {Path}", path);
            RepairDuplicateSheetNames(path);
            var loaded = new XLWorkbook(path);
            DropTables(loaded);
            return loaded;
        }

        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory)) Directory.CreateDirectory(directory);

        _logger.LogWarning("ملف البيانات مش موجود ({Path}) — هيتعمل ملف جديد وهتتملى البيانات الأساسية.", path);
        var workbook = new XLWorkbook();
        workbook.AddWorksheet("README");
        return workbook;
    }

    private void LoadAll()
    {
        LoadTable(Faculties);
        LoadTable(Levels);
        LoadTable(Users);
        LoadTable(Courses);
        LoadTable(GradeComponents);
        LoadTable(Lectures);
        LoadTable(Sections);
        LoadTable(Enrollments);
        LoadTable(GradeEntries);
        LoadTable(ChatRooms);
        LoadTable(ChatMessages);
        LoadTable(Attendance);
        LoadTable(AcademicWarnings);
        LoadTable(StudentFees);
        LoadTable(StudentNotices);
        LoadTable(Exams);
        LoadTable(Rooms);
        LoadTable(Data);
        LoadTable(LoginSessions);
    }

    private void LoadTable<T>(ExcelTable<T> table) where T : class, new()
    {
        var spec = table.Spec;
        if (!_workbook.Worksheets.TryGetWorksheet(spec.Sheet, out var sheet))
        {
            table.Load(Array.Empty<T>());
            return;
        }

        var range = sheet.Tables.FirstOrDefault()?.RangeAddress;
        var headerRow = range?.FirstAddress.RowNumber ?? 1;
        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? headerRow;

        var headerIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var lastColumn = sheet.LastColumnUsed()?.ColumnNumber() ?? 1;
        for (var c = 1; c <= lastColumn; c++)
        {
            var header = sheet.Cell(headerRow, c).GetString().Trim();
            if (header.Length > 0 && !headerIndex.ContainsKey(header)) headerIndex[header] = c;
        }

        var rows = new List<T>();
        var buffer = new string[spec.Columns.Count];

        for (var r = headerRow + 1; r <= lastRow; r++)
        {
            var entity = new T();
            var any = false;
            for (var i = 0; i < spec.Columns.Count; i++)
            {
                var column = spec.Columns[i];
                string value = string.Empty;
                if (headerIndex.TryGetValue(column.Header, out var col))
                {
                    value = sheet.Cell(r, col).GetString().Trim();
                }
                buffer[i] = value;
                if (value.Length > 0) any = true;
                column.Set(entity, value);
            }

            if (!any) continue;
            if (spec.GetId(entity) <= 0) continue;
            rows.Add(entity);
        }

        if (typeof(T) == typeof(LoginSession))
        {
            foreach (var session in rows.Cast<LoginSession>())
            {
                session.IpAddress = _crypto.Unprotect(session.IpAddress);
                session.UserAgent = _crypto.Unprotect(session.UserAgent);
            }
        }

        table.Load(rows);
        _logger.LogInformation("شيت {Sheet}: {Count} صف", spec.Sheet, rows.Count);
    }

    // ------------------------------- ربط العلاقات -------------------------------

    /// <summary>
    /// إعادة بناء العلاقات في الذاكرة. لازم تتندى بعد أي تعديل بيغيّر مفاتيح ربط
    /// (زي SectionId في التسجيلات)، وإلا الشاشات اللي بتقرأ من العلاقات (عدّاد طلبة
    /// المحاضرة، كشوف السكاشن) تفضل شايفة التوزيع القديم لحد إعادة تشغيل الـAPI.
    /// </summary>
    public void RewireGraph() => WireGraph();

    private void WireGraph()
    {
        var faculties = Faculties.Items.ToDictionary(f => f.Id);
        var levels = Levels.Items.ToDictionary(l => l.Id);
        var users = Users.Items.ToDictionary(u => u.Id);
        var courses = Courses.Items.ToDictionary(c => c.Id);
        var lectures = Lectures.Items.ToDictionary(l => l.Id);
        var sections = Sections.Items.ToDictionary(s => s.Id);
        var enrollments = Enrollments.Items.ToDictionary(e => e.Id);
        var components = GradeComponents.Items.ToDictionary(c => c.Id);
        var rooms = ChatRooms.Items.ToDictionary(r => r.Id);

        foreach (var faculty in faculties.Values)
        {
            faculty.Levels.Clear();
            faculty.Courses.Clear();
            faculty.Users.Clear();
            faculty.ChatRooms.Clear();
        }
        foreach (var level in levels.Values)
        {
            level.Students.Clear();
            level.ChatRooms.Clear();
        }
        foreach (var course in courses.Values)
        {
            course.Components.Clear();
            course.Lectures.Clear();
            course.Sections.Clear();
        }
        foreach (var component in components.Values) component.Entries.Clear();
        foreach (var section in sections.Values) section.Enrollments.Clear();
        foreach (var enrollment in enrollments.Values) enrollment.GradeEntries.Clear();
        foreach (var user in users.Values)
        {
            user.Enrollments.Clear();
            user.Messages.Clear();
        }
        foreach (var room in rooms.Values) room.Messages.Clear();

        foreach (var level in levels.Values)
        {
            level.Faculty = faculties.TryGetValue(level.FacultyId, out var f) ? f : null;
            level.Faculty?.Levels.Add(level);
        }

        foreach (var user in users.Values)
        {
            user.Faculty = user.FacultyId.HasValue && faculties.TryGetValue(user.FacultyId.Value, out var f) ? f : null;
            user.Level = user.LevelId.HasValue && levels.TryGetValue(user.LevelId.Value, out var l) ? l : null;
            user.Faculty?.Users.Add(user);
            user.Level?.Students.Add(user);
        }

        foreach (var course in courses.Values)
        {
            course.Faculty = faculties.TryGetValue(course.FacultyId, out var f) ? f : null;
            course.Faculty?.Courses.Add(course);
        }

        foreach (var component in components.Values)
        {
            component.Course = courses.TryGetValue(component.CourseId, out var c) ? c : null;
            component.Course?.Components.Add(component);
        }

        foreach (var lecture in lectures.Values)
        {
            lecture.Course = courses.TryGetValue(lecture.CourseId, out var c) ? c : null;
            lecture.Course?.Lectures.Add(lecture);
            lecture.Doctor = users.TryGetValue(lecture.DoctorId, out var d) ? d : null;
        }

        foreach (var section in sections.Values)
        {
            section.Course = courses.TryGetValue(section.CourseId, out var c) ? c : null;
            section.Course?.Sections.Add(section);
            section.Lecture = lectures.TryGetValue(section.LectureId, out var lec) ? lec : null;
            section.Lecture?.Sections.Add(section);
            section.TeachingAssistant = users.TryGetValue(section.TaId, out var t) ? t : null;
        }

        foreach (var enrollment in enrollments.Values)
        {
            enrollment.Student = users.TryGetValue(enrollment.StudentId, out var s) ? s : null;
            enrollment.Section = sections.TryGetValue(enrollment.SectionId, out var sec) ? sec : null;
            enrollment.Course = courses.TryGetValue(enrollment.CourseId, out var c) ? c : null;
            enrollment.Student?.Enrollments.Add(enrollment);
            enrollment.Section?.Enrollments.Add(enrollment);
        }

        foreach (var entry in GradeEntries.Items)
        {
            entry.Enrollment = enrollments.TryGetValue(entry.EnrollmentId, out var e) ? e : null;
            entry.Component = components.TryGetValue(entry.ComponentId, out var c) ? c : null;
            entry.Enrollment?.GradeEntries.Add(entry);
            entry.Component?.Entries.Add(entry);
        }

        foreach (var room in rooms.Values)
        {
            room.Faculty = room.FacultyId.HasValue && faculties.TryGetValue(room.FacultyId.Value, out var f) ? f : null;
            room.Level = room.LevelId.HasValue && levels.TryGetValue(room.LevelId.Value, out var l) ? l : null;
            room.Faculty?.ChatRooms.Add(room);
            room.Level?.ChatRooms.Add(room);
        }

        foreach (var message in ChatMessages.Items)
        {
            message.Room = rooms.TryGetValue(message.RoomId, out var r) ? r : null;
            message.Sender = users.TryGetValue(message.SenderId, out var u) ? u : null;
            message.Room?.Messages.Add(message);
            message.Sender?.Messages.Add(message);
        }
    }

    /// <summary>لما كيان جديد يتضاف، بنربطه بالكيانات الموجودة على طول بدل إعادة بناء الجراف كله.</summary>
    private void OnAdded(object entity)
    {
        switch (entity)
        {
            case AppUser user:
                user.Faculty = user.FacultyId.HasValue ? Faculties.FirstOrDefault(f => f.Id == user.FacultyId.Value) : null;
                user.Level = user.LevelId.HasValue ? Levels.FirstOrDefault(l => l.Id == user.LevelId.Value) : null;
                user.Faculty?.Users.Add(user);
                user.Level?.Students.Add(user);
                break;
            case Level level:
                level.Faculty = Faculties.FirstOrDefault(f => f.Id == level.FacultyId);
                level.Faculty?.Levels.Add(level);
                break;
            case Course course:
                course.Faculty = Faculties.FirstOrDefault(f => f.Id == course.FacultyId);
                course.Faculty?.Courses.Add(course);
                break;
            case GradeComponent component:
                component.Course = Courses.FirstOrDefault(c => c.Id == component.CourseId);
                component.Course?.Components.Add(component);
                break;
            case Lecture lecture:
                lecture.Course = Courses.FirstOrDefault(c => c.Id == lecture.CourseId);
                lecture.Doctor = Users.FirstOrDefault(u => u.Id == lecture.DoctorId);
                lecture.Course?.Lectures.Add(lecture);
                break;
            case Section section:
                section.Course = Courses.FirstOrDefault(c => c.Id == section.CourseId);
                section.Lecture = Lectures.FirstOrDefault(l => l.Id == section.LectureId);
                section.TeachingAssistant = Users.FirstOrDefault(u => u.Id == section.TaId);
                section.Course?.Sections.Add(section);
                section.Lecture?.Sections.Add(section);
                break;
            case Enrollment enrollment:
                enrollment.Student = Users.FirstOrDefault(u => u.Id == enrollment.StudentId);
                enrollment.Section = Sections.FirstOrDefault(s => s.Id == enrollment.SectionId);
                enrollment.Course = Courses.FirstOrDefault(c => c.Id == enrollment.CourseId);
                enrollment.Student?.Enrollments.Add(enrollment);
                enrollment.Section?.Enrollments.Add(enrollment);
                break;
            case GradeEntry entry:
                entry.Enrollment = Enrollments.FirstOrDefault(e => e.Id == entry.EnrollmentId);
                entry.Component = GradeComponents.FirstOrDefault(c => c.Id == entry.ComponentId);
                entry.Enrollment?.GradeEntries.Add(entry);
                entry.Component?.Entries.Add(entry);
                break;
            case ChatRoom room:
                room.Faculty = room.FacultyId.HasValue ? Faculties.FirstOrDefault(f => f.Id == room.FacultyId.Value) : null;
                room.Level = room.LevelId.HasValue ? Levels.FirstOrDefault(l => l.Id == room.LevelId.Value) : null;
                room.Faculty?.ChatRooms.Add(room);
                break;
            case ChatMessage message:
                message.Room = ChatRooms.FirstOrDefault(r => r.Id == message.RoomId);
                message.Sender = Users.FirstOrDefault(u => u.Id == message.SenderId);
                message.Room?.Messages.Add(message);
                message.Sender?.Messages.Add(message);
                break;
        }
    }

    // ------------------------------- الحفظ -------------------------------

    public Task<int> SaveChangesAsync() => Task.FromResult(SaveChanges());

    /// <summary>
    /// بيسجّل إن فيه تغيير ويخلّي الكتابة الفعلية للملف على الخدمة الخلفية.
    /// السبب: كتابة ملف فيه 180 ألف صف بتاخد ثواني، ومش منطقي كل طلب يستنى.
    /// </summary>
    /// <summary>بيتصدر إشارة لكل تغيير، فالكتابة بتحصل بعد جزء من الثانية بدل ما تستنى المؤقت.</summary>
    public readonly SemaphoreSlim SaveSignal = new(0, 1);

    public int SaveChanges()
    {
        lock (_gate)
        {
            _dirty = true;
            _pendingChanges++;
        }
        // إشارة واحدة كفاية: لو فيه كتابة مستنية، التغيير الجديد هيتكتب معاها.
        if (SaveSignal.CurrentCount == 0) SaveSignal.Release();
        return 0;
    }

    public bool HasPendingChanges
    {
        get
        {
            lock (_gate)
            {
                return _dirty
                    || Faculties.IsDirty || Levels.IsDirty || Users.IsDirty || Courses.IsDirty
                    || GradeComponents.IsDirty || Lectures.IsDirty || Sections.IsDirty || Enrollments.IsDirty
                    || GradeEntries.IsDirty || ChatRooms.IsDirty || ChatMessages.IsDirty
                    || Attendance.IsDirty || AcademicWarnings.IsDirty || StudentFees.IsDirty || StudentNotices.IsDirty || Exams.IsDirty || Rooms.IsDirty
                    || Data.IsDirty || LoginSessions.IsDirty;
            }
        }
    }

    /// <summary>كتابة فعلية للملف — بتتنادى من الخدمة الخلفية أو من endpoint الإدارة.</summary>
    public int Flush()
    {
        lock (_gate)
        {
            var anyDirty = _dirty
                || Faculties.IsDirty || Levels.IsDirty || Users.IsDirty || Courses.IsDirty
                || GradeComponents.IsDirty || Lectures.IsDirty || Sections.IsDirty || Enrollments.IsDirty
                || GradeEntries.IsDirty || ChatRooms.IsDirty || ChatMessages.IsDirty
                || Attendance.IsDirty || AcademicWarnings.IsDirty || StudentFees.IsDirty || StudentNotices.IsDirty || Exams.IsDirty || Rooms.IsDirty
                || Data.IsDirty || LoginSessions.IsDirty;

            if (!anyDirty) return 0;

            var written = 0;
            if (!SuppressLog)
            {
                foreach (var entry in BuildLogEntries()) Data.Add(entry);
            }

            written += Dirty(Faculties);
            written += Dirty(Levels);
            written += Dirty(Users);
            written += Dirty(Courses);
            written += Dirty(GradeComponents);
            written += Dirty(Lectures);
            written += Dirty(Sections);
            written += Dirty(Enrollments);
            written += Dirty(GradeEntries);
            written += Dirty(ChatRooms);
            written += Dirty(ChatMessages);
            written += Dirty(Attendance);
            written += Dirty(AcademicWarnings);
            written += Dirty(StudentFees);
            written += Dirty(StudentNotices);
            written += Dirty(Exams);
            written += Dirty(Rooms);
            written += Dirty(Data);
            written += Dirty(LoginSessions);

            if (written > 0)
            {
                // كتابة ذرّية: بنكتب ملف مؤقت وبعدين نستبدل الأصلي.
                // لو العملية اتقطعت في النص، الملف القديم بيفضل سليم ومفيش ملف نص-نص.
                var temp = Path.ChangeExtension(_path, ".tmp.xlsx");
                try
                {
                    // بنكتب الملف بالبث: صف ورا صف على القرص، من غير ما نبني الملف كله في الذاكرة.
                    // ده اللي بيخلي الحفظ ينفع على سيرفر بذاكرة محدودة.
                    var payloads = new List<StreamingWorkbookWriter.SheetPayload>();
                    AddPayload(payloads, Faculties);
                    AddPayload(payloads, Levels);
                    AddPayload(payloads, Users);
                    AddPayload(payloads, Courses);
                    AddPayload(payloads, GradeComponents);
                    AddPayload(payloads, Lectures);
                    AddPayload(payloads, Sections);
                    AddPayload(payloads, Enrollments);
                    AddPayload(payloads, GradeEntries);
                    AddPayload(payloads, ChatRooms);
                    AddPayload(payloads, ChatMessages);
                    AddPayload(payloads, Attendance);
                    AddPayload(payloads, AcademicWarnings);
                    AddPayload(payloads, StudentFees);
                    AddPayload(payloads, StudentNotices);
                    AddPayload(payloads, Exams);
                    AddPayload(payloads, Rooms);
                    AddPayload(payloads, Data);
                    AddPayload(payloads, LoginSessions);
                    // أي شيت اتكتب من الجداول المربوطة مش بيتكتب تاني من الشيتات الزيادة،
                    // وإلا الملف بيطلع فيه شيتين بنفس الاسم وده ملف غير صالح.
                    var writtenSheets = new HashSet<string>(payloads.Select(p => p.Name), StringComparer.OrdinalIgnoreCase);
                    payloads.AddRange(_extraSheets.Where(e => !writtenSheets.Contains(e.Name)));
                    StreamingWorkbookWriter.Write(temp, payloads);
                    File.Move(temp, _path, overwrite: true);
                    LastSavedAt = DateTime.UtcNow;
                    LastSaveError = null;
                }
                catch (Exception ex)
                {
                    LastSaveError = ex.GetType().Name + ": " + ex.Message;
                    _logger.LogError(ex, "فشل حفظ ملف البيانات في {Path}", _path);
                    throw;
                }
                _logger.LogInformation("تم حفظ {Count} شيت في {Path} ({Changes} تغيير)", written, _path, _pendingChanges);
            }

            MarkAllSaved();
            TakeSnapshot();
            _dirty = false;
            _pendingChanges = 0;

            // التهيئة الأولية بتكتب سطر واحد في Data بس — بعد أول حفظ بنرجّع التسجيل للوضع الطبيعي.
            if (SuppressLog && ClearSuppressAfterFlush)
            {
                SuppressLog = false;
                ClearSuppressAfterFlush = false;
            }

            return written;
        }
    }

    private void MarkAllSaved()
    {
        Faculties.MarkSaved();
        Levels.MarkSaved();
        Users.MarkSaved();
        Courses.MarkSaved();
        GradeComponents.MarkSaved();
        Lectures.MarkSaved();
        Sections.MarkSaved();
        Enrollments.MarkSaved();
        GradeEntries.MarkSaved();
        ChatRooms.MarkSaved();
        ChatMessages.MarkSaved();
        Attendance.MarkSaved();
        AcademicWarnings.MarkSaved();
        StudentFees.MarkSaved();
        StudentNotices.MarkSaved();
        Exams.MarkSaved();
        Rooms.MarkSaved();
        Data.MarkSaved();
        LoginSessions.MarkSaved();
    }

    private int WriteTable<T>(ExcelTable<T> table) where T : class, new()
    {
        var spec = table.Spec;
        var rows = table.Snapshot();
        var changed = table.IsDirty;

        if (!changed && _workbook.Worksheets.TryGetWorksheet(spec.Sheet, out _)) return 0;

        var sheet = _workbook.Worksheets.TryGetWorksheet(spec.Sheet, out var existing)
            ? existing
            : _workbook.Worksheets.Add(spec.Sheet);

        // الجدول القديم بيتشال قبل الكتابة: نطاقه القديم كان بيمنع الصفوف الزيادة إنها تتكتب.
        // الخلايا وتنسيقها بتفضل مكانها — اللي بيتشال هو تعريف الجدول بس، وبيتعاد بنفس الاسم.
        var existingTable = sheet.Tables.FirstOrDefault();
        var tableName = existingTable?.Name ?? spec.Table;
        if (existingTable != null) sheet.Tables.Remove(existingTable.Name);

        var used = sheet.RangeUsed();
        used?.Clear(XLClearOptions.Contents);

        for (var i = 0; i < spec.Columns.Count; i++)
        {
            sheet.Cell(1, i + 1).Value = spec.Columns[i].Header;
        }

        for (var r = 0; r < rows.Count; r++)
        {
            var row = rows[r];
            for (var i = 0; i < spec.Columns.Count; i++)
            {
                var value = spec.Columns[i].Get(row) ?? string.Empty;
                if (typeof(T) == typeof(LoginSession))
                {
                    if (spec.Columns[i].Header == "IpAddress" || spec.Columns[i].Header == "UserAgent")
                    {
                        value = _crypto.Protect(value);
                    }
                }
                sheet.Cell(r + 2, i + 1).Value = value;
            }
        }

        // مفيش CreateTable هنا عن قصد: إعادة إنشاء جدول Excel مع كل حفظ هي اللي كانت
        // بتخلّي ClosedXML يرمي ArgumentOutOfRangeException (Parameter 'id') في
        // TablePartWriter.GenerateTableParts. الجدول زينة (فلتر وتلوين) والصفوف
        // والقيم كلها بتتكتب زي ما هي.
        sheet.SheetView.FreezeRows(1);
        return 1;
    }

    /// <summary>شيتات موجودة في الملف ومش مربوطة بجدول (زي شيت الشرح) — بنحتفظ بيها زي ما هي.</summary>
    private readonly List<StreamingWorkbookWriter.SheetPayload> _extraSheets = new();

    private static int Dirty<T>(ExcelTable<T> table) where T : class, new() => table.IsDirty ? 1 : 0;

    private void AddPayload<T>(List<StreamingWorkbookWriter.SheetPayload> target, ExcelTable<T> table) where T : class, new()
    {
        var spec = table.Spec;
        var rows = table.Snapshot();
        var headers = spec.Columns.Select(c => c.Header).ToList();
        var encrypted = typeof(T) == typeof(LoginSession);
        var columns = spec.Columns;

        // الصفوف بتتحوّل لنصوص وقت الكتابة نفسها (lazy) مش قبلها.
        // قبل كده كل الشيتات كانت بتتحوّل لكومة نصوص في الذاكرة قبل أي كتابة،
        // وده اللي كان بيوصل السيرفر لحد الـOutOfMemory مع 163 ألف صف درجات.
        IEnumerable<IReadOnlyList<string>> Project()
        {
            foreach (var row in rows)
            {
                var values = new string[columns.Count];
                for (var i = 0; i < columns.Count; i++)
                {
                    var value = columns[i].Get(row) ?? string.Empty;
                    if (encrypted && (columns[i].Header == "IpAddress" || columns[i].Header == "UserAgent"))
                    {
                        value = _crypto.Protect(value);
                    }
                    values[i] = value;
                }
                yield return values;
            }
        }

        target.Add(new StreamingWorkbookWriter.SheetPayload { Name = spec.Sheet, Headers = headers, Rows = Project() });
    }

    /// <summary>بياخد الشيتات غير المربوطة من الملف الأصلي عشان تتكتب زي ما هي مع كل حفظ.</summary>
    private void CaptureExtraSheets()
    {
        var mapped = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            Faculties.Spec.Sheet, Levels.Spec.Sheet, Users.Spec.Sheet, Courses.Spec.Sheet,
            GradeComponents.Spec.Sheet, Lectures.Spec.Sheet, Sections.Spec.Sheet,
            Enrollments.Spec.Sheet, GradeEntries.Spec.Sheet, ChatRooms.Spec.Sheet,
            ChatMessages.Spec.Sheet, Attendance.Spec.Sheet, Exams.Spec.Sheet, Rooms.Spec.Sheet,
            Data.Spec.Sheet, LoginSessions.Spec.Sheet
        };

        foreach (var sheet in _workbook.Worksheets)
        {
            if (mapped.Contains(sheet.Name)) continue;
            // شيتات الإصلاح الذاتي (__dup) بتتشال خلاص مع أول حفظ.
            if (sheet.Name.IndexOf("__dup", StringComparison.OrdinalIgnoreCase) >= 0) continue;
            var used = sheet.RangeUsed();
            if (used == null)
            {
                // شيت فاضي (زي شيت الشرح) — بنحتفظ بالاسم عشان الملف يفضل زي ما هو.
                _extraSheets.Add(new StreamingWorkbookWriter.SheetPayload { Name = sheet.Name });
                continue;
            }
            var rows = new List<IReadOnlyList<string>>();
            IReadOnlyList<string> headers = Array.Empty<string>();
            var first = true;
            foreach (var row in used.Rows())
            {
                var values = row.Cells().Select(c => c.GetFormattedString()).ToList();
                if (first) { headers = values; first = false; }
                else rows.Add(values);
            }
            _extraSheets.Add(new StreamingWorkbookWriter.SheetPayload { Name = sheet.Name, Headers = headers, Rows = rows });
        }
    }

    private List<DataLogEntry> BuildLogEntries()
    {
        var entries = new List<DataLogEntry>();
        AddDiff(Faculties, entries);
        AddDiff(Levels, entries);
        AddDiff(Users, entries);
        AddDiff(Courses, entries);
        AddDiff(GradeComponents, entries);
        AddDiff(Lectures, entries);
        AddDiff(Sections, entries);
        AddDiff(Enrollments, entries);
        AddDiff(GradeEntries, entries);
        AddDiff(ChatRooms, entries);
        AddDiff(ChatMessages, entries);
        AddDiff(Attendance, entries);
        // الامتحانات: أي إضافة أو تعديل أو حذف بيتسجل باسم صاحبه ووقته،
        // عشان لو امتحان اختفى يبقى فيه أثر يبان مين شاله.
        AddDiff(Exams, entries);
        AddDiff(Rooms, entries);
        return entries;
    }

    private void AddDiff<T>(ExcelTable<T> table, List<DataLogEntry> entries) where T : class, new()
    {
        var spec = table.Spec;
        _snapshot.TryGetValue(spec.Sheet, out var before);
        before ??= new Dictionary<int, ulong>();

        var seen = new HashSet<int>();
        foreach (var row in table.Snapshot())
        {
            var id = spec.GetId(row);
            seen.Add(id);
            var hash = RowHash(spec, row);

            if (!before.TryGetValue(id, out var oldHash))
            {
                entries.Add(new DataLogEntry
                {
                    EventAt = DateTime.UtcNow,
                    TableName = spec.Sheet,
                    RecordId = id,
                    Action = "Insert",
                    NewValue = DescribeRow(spec, row),
                    ActorUserId = ActorUserId,
                    ActorRole = ActorRole,
                    Note = "إضافة سطر جديد"
                });
                continue;
            }

            if (oldHash == hash) continue;

            // البصمة بتقول إن السطر اتغير. القيم القديمة مش محفوظة (عشان الذاكرة)،
            // فالسطر بيسجل القيمة الجديدة، والقيمة القديمة بتبان من سطر الإضافة الأصلي.
            entries.Add(new DataLogEntry
            {
                EventAt = DateTime.UtcNow,
                TableName = spec.Sheet,
                RecordId = id,
                Action = "Update",
                NewValue = DescribeRow(spec, row),
                ActorUserId = ActorUserId,
                ActorRole = ActorRole,
                Note = "تعديل قيمة"
            });
        }

        foreach (var pair in before)
        {
            if (seen.Contains(pair.Key)) continue;
            entries.Add(new DataLogEntry
            {
                EventAt = DateTime.UtcNow,
                TableName = spec.Sheet,
                RecordId = pair.Key,
                Action = "Delete",
                ActorUserId = ActorUserId,
                ActorRole = ActorRole,
                Note = "حذف سطر"
            });
        }
    }

    /// <summary>بصمة 64-بت لسطر: بتتغير لو أي خلية اتغيرت، وبتاخد 8 بايت بدل نص كامل.</summary>
    private static ulong RowHash<T>(SheetSpec<T> spec, T row) where T : class, new()
    {
        var hash = 1469598103934665603UL;
        for (var i = 0; i < spec.Columns.Count; i++)
        {
            var value = spec.Columns[i].Get(row) ?? string.Empty;
            foreach (var ch in value)
            {
                hash ^= ch;
                hash *= 1099511628211UL;
            }
            hash ^= 0x1F;
            hash *= 1099511628211UL;
        }
        return hash;
    }

    private static string DescribeRow<T>(SheetSpec<T> spec, T row) where T : class, new()
    {
        var parts = new List<string>();
        for (var i = 0; i < spec.Columns.Count; i++)
        {
            var value = spec.Columns[i].Get(row) ?? string.Empty;
            if (string.IsNullOrWhiteSpace(value)) continue;
            parts.Add(spec.Columns[i].Header + "=" + value);
            if (parts.Count == 3) break;
        }
        return string.Join(", ", parts);
    }

    private static string Describe<T>(SheetSpec<T> spec, string[] cells) where T : class, new()
    {
        var parts = new List<string>();
        for (var i = 0; i < spec.Columns.Count && i < cells.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(cells[i])) continue;
            parts.Add(spec.Columns[i].Header + "=" + cells[i]);
            if (parts.Count == 3) break;
        }
        return string.Join(", ", parts);
    }

    private void TakeSnapshot()
    {
        var snapshot = new Dictionary<string, Dictionary<int, ulong>>();
        foreach (var (sheet, rows) in SnapshotOf(Faculties)) snapshot[sheet] = rows;
        foreach (var (sheet, rows) in SnapshotOf(Levels)) snapshot[sheet] = rows;
        foreach (var (sheet, rows) in SnapshotOf(Users)) snapshot[sheet] = rows;
        foreach (var (sheet, rows) in SnapshotOf(Courses)) snapshot[sheet] = rows;
        foreach (var (sheet, rows) in SnapshotOf(GradeComponents)) snapshot[sheet] = rows;
        foreach (var (sheet, rows) in SnapshotOf(Lectures)) snapshot[sheet] = rows;
        foreach (var (sheet, rows) in SnapshotOf(Sections)) snapshot[sheet] = rows;
        foreach (var (sheet, rows) in SnapshotOf(Enrollments)) snapshot[sheet] = rows;
        foreach (var (sheet, rows) in SnapshotOf(GradeEntries)) snapshot[sheet] = rows;
        foreach (var (sheet, rows) in SnapshotOf(ChatRooms)) snapshot[sheet] = rows;
        foreach (var (sheet, rows) in SnapshotOf(ChatMessages)) snapshot[sheet] = rows;
        foreach (var (sheet, rows) in SnapshotOf(Attendance)) snapshot[sheet] = rows;
        foreach (var (sheet, rows) in SnapshotOf(Exams)) snapshot[sheet] = rows;
        foreach (var (sheet, rows) in SnapshotOf(Rooms)) snapshot[sheet] = rows;
        _snapshot = snapshot;
    }

    private static IEnumerable<(string, Dictionary<int, ulong>)> SnapshotOf<T>(ExcelTable<T> table) where T : class, new()
    {
        var spec = table.Spec;
        var rows = new Dictionary<int, ulong>();
        foreach (var row in table.Snapshot()) rows[spec.GetId(row)] = RowHash(spec, row);
        yield return (spec.Sheet, rows);
    }
}
