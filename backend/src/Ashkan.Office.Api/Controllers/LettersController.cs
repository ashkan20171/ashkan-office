using System.Security.Claims;
using Ashkan.Office.Api.Contracts;
using Ashkan.Office.Api.Data;
using Ashkan.Office.Api.Models;
using Ashkan.Office.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Office.Api.Controllers;

[ApiController, Authorize, Route("api/letters")]
public sealed class LettersController(OfficeDbContext db, AuditService audit) : ControllerBase
{
    private Guid UserId => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : Guid.Empty;
    private bool IsPrivileged => User.IsInRole("Admin") || User.IsInRole("Manager");
    private async Task<Guid?> CurrentDepartmentId() => await db.Users.Where(u => u.Id == UserId).Select(u => u.DepartmentId).FirstOrDefaultAsync();
    private async Task<bool> CanTargetUser(Guid targetUserId) {
        if (IsPrivileged) return await db.Users.AnyAsync(u => u.Id == targetUserId && u.IsActive);
        var departmentId = await CurrentDepartmentId();
        return departmentId != null && await db.Users.AnyAsync(u => u.Id == targetUserId && u.IsActive &&
            (u.DepartmentId == departmentId || db.UserDepartmentMemberships.Any(m => m.UserId == u.Id && m.DepartmentId == departmentId)));
    }

    private IQueryable<OfficeLetter> VisibleLetters() => IsPrivileged
        ? db.Letters.AsQueryable()
        : db.Letters.Where(x => x.CreatedById == UserId || x.AssignedToId == UserId ||
            (x.AssignedDepartmentId != null && db.Users.Any(u => u.Id == UserId &&
                (u.DepartmentId == x.AssignedDepartmentId || db.UserDepartmentMemberships.Any(m => m.UserId == u.Id && m.DepartmentId == x.AssignedDepartmentId)))));

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? search, [FromQuery] LetterStatus? status,
        [FromQuery] LetterType? type, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        IQueryable<OfficeLetter> q = VisibleLetters().AsNoTracking().Include(x => x.CreatedBy).Include(x => x.AssignedTo).Include(x => x.AssignedDepartment);
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(x => x.Subject.Contains(search) || x.Number.Contains(search) || x.SenderName.Contains(search));
        if (status.HasValue) q = q.Where(x => x.Status == status); if (type.HasValue) q = q.Where(x => x.Type == type);
        var total = await q.CountAsync(); var rows = await q.OrderByDescending(x => x.CreatedAtUtc).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return Ok(new { total, page, pageSize, items = rows.Select(x => Map(x, false)) });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var x = await VisibleLetters().AsNoTracking().Include(x => x.CreatedBy).Include(x => x.AssignedTo)
            .Include(x => x.AssignedDepartment).Include(x => x.Actions).ThenInclude(a => a.Actor)
            .Include(x => x.Actions).ThenInclude(a => a.TargetUser).Include(x => x.Actions).ThenInclude(a => a.TargetDepartment)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (x is null) return NotFound();
        return Ok(new { letter = Map(x) with { Body = x.Body, AssignedDepartmentName = x.AssignedDepartment?.Name },
            history = x.Actions.OrderByDescending(a => a.CreatedAtUtc).Select(a => new { a.Id, a.Action, a.Note, a.CreatedAtUtc,
                ActorName = a.Actor == null ? "کاربر" : a.Actor.DisplayName,
                TargetUserName = a.TargetUser == null ? null : a.TargetUser.DisplayName,
                TargetDepartmentName = a.TargetDepartment == null ? null : a.TargetDepartment.Name }) });
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateLetterRequest r)
    {
        if (UserId == Guid.Empty) return Unauthorized();
        if (r.AssignedToId is not null && !await CanTargetUser(r.AssignedToId.Value)) return BadRequest(new { message = "کاربر مقصد معتبر نیست یا خارج از محدوده واحد شماست." });
        var now = DateTime.UtcNow; var count = await db.Letters.CountAsync(x => x.CreatedAtUtc.Year == now.Year);
        var x = new OfficeLetter { Number = $"{now.Year}-{count + 1:0000}", Subject = r.Subject.Trim(), Body = r.Body ?? "", Type = r.Type,
            Priority = r.Priority, RecipientName = r.RecipientName, AssignedToId = r.AssignedToId, CreatedById = UserId,
            SenderName = User.Identity?.Name ?? "کاربر", DueAtUtc = r.DueAtUtc, Status = LetterStatus.Registered };
        db.Letters.Add(x); db.LetterActions.Add(new LetterAction { LetterId = x.Id, ActorId = UserId, Action = "Created", Note = "ثبت اولیه نامه" });
        await db.SaveChangesAsync(); await audit.WriteAsync("LetterCreated", "OfficeLetter", x.Id.ToString());
        await db.Entry(x).Reference(a => a.CreatedBy).LoadAsync(); await db.Entry(x).Reference(a => a.AssignedTo).LoadAsync();
        return CreatedAtAction(nameof(Get), new { id = x.Id }, Map(x));
    }

    [HttpPost("{id:guid}/refer")]
    public async Task<IActionResult> Refer(Guid id, ReferLetterRequest r)
    {
        if ((r.TargetUserId is null) == (r.TargetDepartmentId is null)) return BadRequest(new { message = "دقیقاً یک مقصد (کاربر یا واحد) انتخاب کنید." });
        var x = await VisibleLetters().FirstOrDefaultAsync(x => x.Id == id); if (x is null) return NotFound();
        if (r.TargetUserId is not null && !await CanTargetUser(r.TargetUserId.Value)) return BadRequest(new { message = "کاربر مقصد معتبر نیست یا خارج از محدوده واحد شماست." });
        if (r.TargetDepartmentId is not null) {
            var departmentId = await CurrentDepartmentId();
            if (!await db.Departments.AnyAsync(d => d.Id == r.TargetDepartmentId) || (!IsPrivileged && (departmentId == null || departmentId != r.TargetDepartmentId)))
                return BadRequest(new { message = "واحد مقصد معتبر نیست یا خارج از محدوده واحد شماست." });
        }
        x.AssignedToId = r.TargetUserId; x.AssignedDepartmentId = r.TargetDepartmentId; x.Status = LetterStatus.Referred;
        db.LetterActions.Add(new LetterAction { LetterId = x.Id, ActorId = UserId, Action = "Referred", Note = r.Note,
            TargetUserId = r.TargetUserId, TargetDepartmentId = r.TargetDepartmentId });
        var recipients = r.TargetUserId is not null
            ? new[] { r.TargetUserId.Value }
            : await db.Users.Where(u => u.IsActive && u.DepartmentId == r.TargetDepartmentId).Select(u => u.Id).ToArrayAsync();
        foreach (var recipientId in recipients.Where(id => id != UserId).Distinct())
            NotificationsController.Add(db, recipientId, "نامه جدید برای شما ارجاع شد", $"نامه «{x.Subject}» جهت بررسی ارجاع شده است.", "Letter", x.Id.ToString());
        await db.SaveChangesAsync(); await audit.WriteAsync("LetterReferred", "OfficeLetter", x.Id.ToString());
        return Ok(new { message = "نامه با موفقیت ارجاع شد.", status = x.Status });
    }

    [HttpPost("{id:guid}/accept")]
    public Task<IActionResult> Accept(Guid id, LetterActionRequest r) => ChangeState(id, LetterStatus.InReview, "Accepted", r.Note);
    [HttpPost("{id:guid}/complete")]
    public Task<IActionResult> Complete(Guid id, LetterActionRequest r) => ChangeState(id, LetterStatus.Completed, "Completed", r.Note);
    [HttpPost("{id:guid}/return")]
    public Task<IActionResult> Return(Guid id, LetterActionRequest r) => ChangeState(id, LetterStatus.Registered, "Returned", r.Note);

    private async Task<IActionResult> ChangeState(Guid id, LetterStatus status, string action, string note)
    {
        var x = await VisibleLetters().FirstOrDefaultAsync(x => x.Id == id); if (x is null) return NotFound();
        if (!IsPrivileged && x.AssignedToId != UserId && !(x.AssignedDepartmentId != null && await db.Users.AnyAsync(u => u.Id == UserId &&
            (u.DepartmentId == x.AssignedDepartmentId || db.UserDepartmentMemberships.Any(m => m.UserId == UserId && m.DepartmentId == x.AssignedDepartmentId)))))
            return Forbid();
        if (!IsPrivileged && x.AssignedDepartmentId is Guid targetDepartment &&
            await db.DepartmentUserRoles.AnyAsync(r => r.UserId == UserId && r.DepartmentId == targetDepartment && r.RoleName == "Viewer"))
            return Forbid();
        if (string.IsNullOrWhiteSpace(note)) return BadRequest(new { message = "ثبت توضیحات اقدام الزامی است." });
        x.Status = status; if (action == "Returned") { x.AssignedToId = null; x.AssignedDepartmentId = null; } db.LetterActions.Add(new LetterAction { LetterId = x.Id, ActorId = UserId, Action = action, Note = note.Trim() });
        await db.SaveChangesAsync(); await audit.WriteAsync($"Letter{action}", "OfficeLetter", x.Id.ToString());
        return Ok(new { message = "وضعیت نامه به‌روزرسانی شد.", status = x.Status });
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, UpdateLetterStatusRequest r)
    {
        if (!IsPrivileged) return Forbid(); var x = await db.Letters.FindAsync(id); if (x is null) return NotFound();
        x.Status = r.Status; db.LetterActions.Add(new LetterAction { LetterId = id, ActorId = UserId, Action = "StatusChanged", Note = $"تغییر وضعیت به {r.Status}" });
        await db.SaveChangesAsync(); await audit.WriteAsync("LetterStatusChanged", "OfficeLetter", id.ToString()); return NoContent();
    }

    private static LetterDto Map(OfficeLetter x, bool includeBody = true) => new(x.Id, x.Number, x.Subject, x.Type, x.Status, x.Priority, x.SenderName,
        x.RecipientName, x.CreatedBy?.DisplayName ?? "", x.AssignedTo?.DisplayName ?? x.AssignedDepartment?.Name, x.CreatedAtUtc, x.DueAtUtc, includeBody ? x.Body : null, x.AssignedDepartment?.Name);
}
