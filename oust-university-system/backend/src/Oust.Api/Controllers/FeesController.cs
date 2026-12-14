using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oust.Api.Data.Excel;
using Oust.Api.Models;
using Oust.Api.Services;

namespace Oust.Api.Controllers;

/// <summary>
/// المصاريف الدراسية: الأدمن بيشوف كل الطلبة، الكل «مدفوع» افتراضيًا، ويقدر يعلّم أي حد «غير مدفوع».
/// الطالب بيشوف حالته بس، ومفيش أي مبالغ في النظام. الإشعار جوه النظام بس — مفيش بريد.
/// </summary>
[ApiController]
[Route("api/fees")]
[Authorize]
public class FeesController : ControllerBase
{
    private readonly ExcelDataContext _db;
    public FeesController(ExcelDataContext db) => _db = db;

    private string StatusOf(int studentId)
    {
        var row = _db.StudentFees.FirstOrDefault(f => f.StudentId == studentId);
        return row == null ? "Paid" : (string.IsNullOrWhiteSpace(row.Status) ? "Paid" : row.Status);
    }

    /// <summary>شاشة «المصاريف الدراسية للطلاب» — كل الطلبة وحالتهم.</summary>
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public IActionResult List([FromQuery] string? q, [FromQuery] string? status,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 25;
        if (pageSize > 200) pageSize = 200;
        // حالة الدفع بتتقرأ مرة واحدة في خريطة، بدل بحث في الشيت لكل طالب.
        var statusById = _db.StudentFees
            .GroupBy(f => f.StudentId)
            .ToDictionary(g => g.Key, g => string.IsNullOrWhiteSpace(g.Last().Status) ? "Paid" : g.Last().Status);

        var rows = _db.Users
            .Where(u => u.Role == UserRole.Student)
            .Select(u => new { u.Id, u.Username, u.FullName, FacultyId = u.FacultyId })
            .ToList()
            .Select(u => new
            {
                studentId = u.Id,
                code = u.Username,
                fullName = u.FullName,
                facultyId = u.FacultyId,
                status = statusById.TryGetValue(u.Id, out var st) ? st : "Paid"
            });

        if (!string.IsNullOrWhiteSpace(q))
        {
            var needle = q.Trim();
            rows = rows.Where(r => r.code.Contains(needle, StringComparison.OrdinalIgnoreCase)
                                || r.fullName.Contains(needle, StringComparison.Ordinal));
        }
        if (!string.IsNullOrWhiteSpace(status))
            rows = rows.Where(r => string.Equals(r.status, status, StringComparison.OrdinalIgnoreCase));

        var list = rows.OrderBy(r => r.code).ToList();
        var pages = (int)Math.Ceiling(list.Count / (double)pageSize);
        if (pages > 0 && page > pages) page = pages;
        var slice = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return Ok(new { total = list.Count, page, pageSize, pages, rows = slice });
    }

    /// <summary>الأدمن بيغيّر حالة الدفع لطالب.</summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Set([FromBody] SetFeeRequest request)
    {
        if (request == null || request.StudentId <= 0)
            return BadRequest(new { message = "اختار الطالب." });

        var student = _db.Users.FirstOrDefault(u => u.Id == request.StudentId);
        if (student == null || student.Role != UserRole.Student)
            return BadRequest(new { message = "الطالب غير موجود." });

        var status = string.Equals(request.Status, "Unpaid", StringComparison.OrdinalIgnoreCase) ? "Unpaid" : "Paid";
        var previous = StatusOf(student.Id);
        var row = _db.StudentFees.FirstOrDefault(f => f.StudentId == student.Id);
        if (row == null)
        {
            row = new StudentFee { StudentId = student.Id, Status = status, UpdatedById = User.GetUserId(), UpdatedAt = DateTime.UtcNow };
            _db.StudentFees.Add(row);
        }
        else
        {
            row.Status = status;
            row.UpdatedById = User.GetUserId();
            row.UpdatedAt = DateTime.UtcNow;
            _db.StudentFees.Update(row);
        }

        // إشعار واحد مفتوح بس لحالة «غير مدفوع»، وبيتقفل لما الحالة ترجع مدفوع.
        var openNotices = _db.StudentNotices
            .Where(n => n.StudentId == student.Id && n.Kind == "Fees" && n.ReadAt == null)
            .ToList();

        if (status == "Unpaid" && previous != "Unpaid")
        {
            if (openNotices.Count == 0)
                _db.StudentNotices.Add(new StudentNotice
                {
                    StudentId = student.Id,
                    Kind = "Fees",
                    Title = "المصاريف الدراسية",
                    Body = "مصاريفك الدراسية لسه متسددتش. يرجى التوجه للكلية لدفع المصاريف.",
                    CreatedAt = DateTime.UtcNow
                });
        }
        else if (status == "Paid")
        {
            foreach (var notice in openNotices)
            {
                notice.ReadAt = DateTime.UtcNow;
                _db.StudentNotices.Update(notice);
            }
        }

        await _db.SaveChangesAsync();
        return Ok(new { ok = true, studentId = student.Id, status });
    }

    /// <summary>حالة الطالب نفسه + إشعاراته.</summary>
    [HttpGet("mine")]
    [Authorize(Roles = "Student")]
    public IActionResult Mine()
    {
        var userId = User.GetUserId();
        var notices = _db.StudentNotices
            .Where(n => n.StudentId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(50)
            .Select(n => new { n.Id, n.Kind, n.Title, n.Body, n.CreatedAt, n.ReadAt })
            .ToList();
        return Ok(new { status = StatusOf(userId), notices });
    }

    /// <summary>الطالب بيعلّم إشعار كمقروء.</summary>
    [HttpPost("notices/{id:int}/read")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> MarkRead(int id)
    {
        var userId = User.GetUserId();
        var notice = _db.StudentNotices.FirstOrDefault(n => n.Id == id && n.StudentId == userId);
        if (notice == null) return NotFound(new { message = "الإشعار غير موجود." });
        if (notice.ReadAt == null)
        {
            notice.ReadAt = DateTime.UtcNow;
            _db.StudentNotices.Update(notice);
            await _db.SaveChangesAsync();
        }
        return Ok(new { ok = true });
    }
}

public class SetFeeRequest
{
    public int StudentId { get; set; }
    public string Status { get; set; } = "Paid";
}
