using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oust.Api.Data;
using Oust.Api.DataStructures;
using Oust.Api.Models;
using Oust.Api.Services;

namespace Oust.Api.Controllers;

/// <summary>
/// نقاط نهاية بتعرض البنيات المكتوبة بأيدينا على بيانات النظام الحقيقية:
/// UniversityTree (كلية ← فرقة ← مقرر ← سكشن)، BST لكتالوج المقررات،
/// Graph لخطة الدراسة والمتطلبات، والطابور الدائري لقائمة الانتظار.
/// </summary>
[ApiController]
[Route("api/structures")]
[Authorize]
public class StructuresController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly SectionWaitingList _waitingList;

    public StructuresController(AppDbContext db, SectionWaitingList waitingList)
    {
        _db = db;
        _waitingList = waitingList;
    }

    /// <summary>شجرة الجامعة كاملة (UniversityTree) — عدد العقد والارتفاع ومسار مثال.</summary>
    [HttpGet("university-tree")]
    public async Task<IActionResult> UniversityTree()
    {
        var faculties = await _db.Faculties.OrderBy(f => f.Id).ToListAsync();
        var levels = await _db.Levels.OrderBy(l => l.FacultyId).ThenBy(l => l.Number).ToListAsync();
        var courses = await _db.Courses.OrderBy(c => c.Code).ToListAsync();
        var sections = await _db.Sections.OrderBy(s => s.Id).ToListAsync();

        var tree = new UniversityTree();
        var facultyNodes = new Dictionary<int, UniversityTree.TreeNode>();
        var levelNodes = new Dictionary<int, UniversityTree.TreeNode>();
        var courseNodes = new Dictionary<int, UniversityTree.TreeNode>();

        foreach (var faculty in faculties)
        {
            facultyNodes[faculty.Id] = tree.AddFaculty(faculty.Code, faculty.NameAr, faculty.Id);
        }

        foreach (var level in levels)
        {
            if (!facultyNodes.TryGetValue(level.FacultyId, out var facultyNode)) continue;
            levelNodes[level.Id] = tree.AddLevel(facultyNode, level.Number, level.NameAr, level.Id);
        }

        foreach (var course in courses)
        {
            var level = levels.FirstOrDefault(l => l.FacultyId == course.FacultyId && l.Number == course.LevelNumber);
            if (level == null || !levelNodes.TryGetValue(level.Id, out var levelNode)) continue;
            courseNodes[course.Id] = tree.AddCourse(levelNode, course.Code, course.NameAr, course.Id, course.CreditHours);
        }

        foreach (var section in sections)
        {
            if (!courseNodes.TryGetValue(section.CourseId, out var courseNode)) continue;
            tree.AddSection(courseNode, section.Id, section.Day, section.StartTime + "-" + section.EndTime, section.Room);
        }

        var sampleCourse = courses.FirstOrDefault();

        return Ok(new
        {
            structure = "UniversityTree (كلية ← فرقة ← مقرر ← سكشن)",
            nodeCount = tree.CountNodes(),
            height = tree.Height(),
            faculties = tree.Root.Children.Count,
            levels = levelNodes.Count,
            courses = courseNodes.Count,
            sections = sections.Count,
            samplePath = sampleCourse == null ? null : tree.DescribePath(sampleCourse.Code),
            tree = Serialize(tree.Root, 0)
        });
    }

    private static object Serialize(UniversityTree.TreeNode node, int depth) => new
    {
        kind = node.Kind,
        code = node.Code,
        name = node.Name,
        extra = node.Extra,
        childCount = node.Children.Count,
        // بنعرض أول مستويين وتفاصيل الأوراق فقط عشان الـJSON ميبقاش ضخم
        children = depth < 2 ? node.Children.Select(child => Serialize(child, depth + 1)).ToList() : null
    };

    /// <summary>كتالوج المقررات مرتّب بكود المقرر عبر BST InOrder — O(n) بدون أي Sort.</summary>
    [HttpGet("catalog-sorted")]
    public async Task<IActionResult> CatalogSorted()
    {
        var courses = await _db.Courses
            .Select(c => new { c.Code, c.NameAr, c.CreditHours, c.LevelNumber, c.PrerequisiteCode })
            .ToListAsync();

        var tree = new BinarySearchTree<string, string>();
        foreach (var course in courses) tree.Insert(course.Code, course.NameAr);

        var sorted = tree.InOrder().Select(pair => new { code = pair.Key, nameAr = pair.Value }).ToList();

        return Ok(new
        {
            structure = "BinarySearchTree<string,string> — InOrder",
            count = tree.Count,
            height = tree.Height(),
            sortedBy = "course code (InOrder)",
            courses = sorted
        });
    }

    /// <summary>
    /// خطة دراسة مقترحة: رسم بياني للمتطلبات + ترتيب طوبولوجي (Graph) + كشف دواير،
    /// وBFS بيطلع أقصر سلسلة متطلبات لمقرر معيّن.
    /// </summary>
    [HttpGet("study-plan")]
    public async Task<IActionResult> StudyPlan([FromQuery] string course = null)
    {
        var facultyId = User.GetFacultyId();
        var query = _db.Courses.AsQueryable();
        if (facultyId.HasValue) query = query.Where(c => c.FacultyId == facultyId.Value);

        var courses = await query.OrderBy(c => c.LevelNumber).ThenBy(c => c.Code).ToListAsync();
        var resolver = new PrerequisiteResolver(courses.Select(c => (c.Code, c.PrerequisiteCode ?? string.Empty)));
        var graph = resolver.ToGraph();
        var order = graph.TopologicalSort();

        var codeById = courses.Select((c, index) => new { c.Code, index }).ToDictionary(x => x.index, x => x.Code);
        var studyOrder = order == null
            ? new List<string>()
            : order.Select(id => codeById.TryGetValue(id, out var code) ? code : "#" + id).ToList();

        var target = string.IsNullOrWhiteSpace(course) ? courses.FirstOrDefault()?.Code : course;
        var chain = string.IsNullOrWhiteSpace(target) ? new List<string>() : resolver.ChainOf(target);

        return Ok(new
        {
            structure = "Graph (Adjacency List) + TopologicalSort + BFS",
            vertices = graph.VertexCount,
            edges = graph.EdgeCount,
            hasCycle = graph.HasCycle(),
            studyOrder,
            prerequisiteChainOf = target,
            chain = chain,
            facultyScope = facultyId.HasValue ? "كلية المستخدم" : "كل الكليات"
        });
    }

    /// <summary>هل الطالب يقدر يسجّل المقرر؟ عودية على سلسلة المتطلبات + memo.</summary>
    [HttpPost("can-enroll")]
    public async Task<IActionResult> CanEnroll([FromBody] CanEnrollRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Code))
            return BadRequest(new { message = "اكتب كود المقرر." });

        var userId = User.GetUserId();
        var enrolled = await _db.Enrollments
            .Include(e => e.Course)
            .Where(e => e.StudentId == userId)
            .Select(e => e.Course.Code)
            .ToListAsync();

        var facultyId = User.GetFacultyId();
        var query = _db.Courses.AsQueryable();
        if (facultyId.HasValue) query = query.Where(c => c.FacultyId == facultyId.Value);
        var courses = await query.ToListAsync();

        var resolver = new PrerequisiteResolver(courses.Select(c => (c.Code, c.PrerequisiteCode ?? string.Empty)));
        var enrolledSet = new HashSet<string>(enrolled, StringComparer.OrdinalIgnoreCase);
        var canEnroll = resolver.CanEnroll(request.Code, enrolledSet);

        return Ok(new
        {
            code = request.Code,
            canEnroll,
            reason = canEnroll ? "المتطلبات السابقة مكتملة أو مفيش متطلبات." : "فيه متطلب في السلسلة مش متسجل.",
            chain = resolver.ChainOf(request.Code),
            enrolledCourses = enrolled,
            structure = "PrerequisiteResolver (Recursion + HashSet + Dictionary memo)"
        });
    }

    /// <summary>الانضمام لقائمة انتظار سكشن وصل للحد الأقصى (طابور دائري).</summary>
    [HttpPost("waitlist/{sectionId:int}")]
    public async Task<IActionResult> JoinWaitlist(int sectionId)
    {
        var section = await _db.Sections.Include(s => s.Enrollments)
            .FirstOrDefaultAsync(s => s.Id == sectionId);
        if (section == null) return NotFound(new { message = "السكشن غير موجود." });

        var userId = User.GetUserId();
        var enrolledCount = section.Enrollments.Count;
        var isFull = enrolledCount >= section.Capacity;

        if (!isFull)
            return Ok(new { sectionId, isFull = false, message = "السكشن لسه فيه أماكن، سجّل مباشرة.", enrolledCount, capacity = section.Capacity });

        var position = _waitingList.Enqueue(sectionId, userId);
        if (position == -1)
            return StatusCode(StatusCodes.Status429TooManyRequests, new { message = "قائمة الانتظار مليانة (50). جرّب سكشن تاني." });

        return Ok(new
        {
            sectionId,
            isFull = true,
            position,
            alreadyWaiting = position == 0,
            enrolledCount,
            capacity = section.Capacity,
            structure = "SectionWaitingList (CircularQueue, capacity 50)"
        });
    }
}

public class CanEnrollRequest
{
    public string Code { get; set; } = string.Empty;
}
