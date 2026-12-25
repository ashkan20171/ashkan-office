using System.Security.Claims;
using Ashkan.Office.Api.Data;
using Ashkan.Office.Api.Models;
using Ashkan.Office.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Office.Api.Controllers;

[ApiController, Authorize, Route("api/letters/{letterId:guid}/approvals")]
public sealed class LetterApprovalsController(OfficeDbContext db, AuditService audit) : ControllerBase
{
    private Guid UserId => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : Guid.Empty;
    private bool IsAdmin => User.IsInRole("Admin");

    public sealed record ApprovalStageRequest(List<Guid> ApproverIds, string Mode = "Sequential", int? RequiredApprovals = null);
    public sealed record SubmitApprovalRequest(List<Guid> ApproverIds, string? Note, string? Mode = "Sequential", int? RequiredApprovals = null, List<ApprovalStageRequest>? Stages = null);
    public sealed record DecisionRequest(string Comment);

    [HttpGet]
    public async Task<IActionResult> Get(Guid letterId)
    {
        if (!await CanSeeLetter(letterId)) return NotFound();
        var rows = await db.LetterApprovalSteps.AsNoTracking().Where(x => x.LetterId == letterId)
            .Include(x => x.Approver).OrderBy(x => x.Sequence)
            .Select(x => new { x.Id, x.Sequence, x.ApproverId, ApproverName = x.Approver!.DisplayName,
                x.Decision, x.Comment, x.Mode, x.RequiredApprovals, x.CreatedAtUtc, x.DecidedAtUtc }).ToListAsync();
        return Ok(rows);
    }

    [HttpGet("eligible-approvers")]
    public async Task<IActionResult> EligibleApprovers(Guid letterId)
    {
        var letter = await db.Letters.AsNoTracking().FirstOrDefaultAsync(x => x.Id == letterId);
        if (letter is null) return NotFound();
        if (!IsAdmin && letter.CreatedById != UserId) return Forbid();
        if (await db.LetterApprovalSteps.AnyAsync(x => x.LetterId == letterId))
            return Conflict(new { message = "برای این نامه گردش تأیید ثبت شده است." });

        var departmentApprovers = db.DepartmentUserRoles.Where(r =>
            new[] { "DepartmentManager", "DeputyManager", "Supervisor" }.Contains(r.RoleName))
            .Select(r => r.UserId);
        var adminApprovers = db.UserRoles.Join(db.Roles, ur => ur.RoleId, role => role.Id,
            (ur, role) => new { ur.UserId, role.Name })
            .Where(x => x.Name == "Admin").Select(x => x.UserId);
        var eligibleIds = await departmentApprovers.Union(adminApprovers).Distinct().ToListAsync();
        var rows = await db.Users.AsNoTracking().Where(u => u.IsActive && eligibleIds.Contains(u.Id))
            .OrderBy(u => u.DisplayName)
            .Select(u => new { u.Id, u.DisplayName, DepartmentName = u.Department == null ? null : u.Department.Name })
            .ToListAsync();
        return Ok(rows);
    }

    [HttpPost("submit")]
    public async Task<IActionResult> Submit(Guid letterId, SubmitApprovalRequest request)
    {
        IReadOnlyList<ApprovalStageRequest> stages = request.Stages is { Count: > 0 }
            ? request.Stages
            : new List<ApprovalStageRequest> { new(request.ApproverIds ?? [], request.Mode ?? "Sequential", request.RequiredApprovals) };
        if (stages.Count is < 1 or > 10 || stages.Any(x => x.ApproverIds is null || x.ApproverIds.Count is < 1 or > 10))
            return BadRequest(new { message = "گردش باید بین ۱ تا ۱۰ مرحله و هر مرحله بین ۱ تا ۱۰ تأییدکننده داشته باشد." });
        var allIds = stages.SelectMany(x => x.ApproverIds).ToList();
        if (allIds.Count > 30 || allIds.Distinct().Count() != allIds.Count)
            return BadRequest(new { message = "تأییدکنندگان باید یکتا باشند و مجموع آن‌ها از ۳۰ نفر بیشتر نشود." });
        var normalized = new List<(List<Guid> Ids, string Mode, int Required)>();
        foreach (var stage in stages)
        {
            var mode = string.Equals(stage.Mode, "Parallel", StringComparison.OrdinalIgnoreCase) ? "Parallel" : "Sequential";
            var required = mode == "Parallel" ? stage.RequiredApprovals ?? stage.ApproverIds.Count : 1;
            if (required < 1 || required > stage.ApproverIds.Count)
                return BadRequest(new { message = "حدنصاب هر مرحله موازی باید بین ۱ و تعداد اعضای همان مرحله باشد." });
            if (mode == "Sequential" && stage.ApproverIds.Count > 1)
                return BadRequest(new { message = "در مرحله متوالی هر مرحله باید یک تأییدکننده داشته باشد؛ برای چند نفر، مراحل جداگانه تعریف کنید." });
            normalized.Add((stage.ApproverIds, mode, required));
        }
        var letter = await db.Letters.FirstOrDefaultAsync(x => x.Id == letterId);
        if (letter is null) return NotFound();
        if (!IsAdmin && letter.CreatedById != UserId) return Forbid();
        if (await db.LetterApprovalSteps.AnyAsync(x => x.LetterId == letterId))
            return Conflict(new { message = "برای این نامه گردش تأیید ثبت شده است." });

        var active = await db.Users.Where(u => allIds.Contains(u.Id) && u.IsActive).Select(u => u.Id).ToListAsync();
        if (active.Count != allIds.Count) return BadRequest(new { message = "یک یا چند تأییدکننده فعال و معتبر نیستند." });
        var eligible = await db.DepartmentUserRoles.Where(r => allIds.Contains(r.UserId) &&
            new[] { "DepartmentManager", "DeputyManager", "Supervisor" }.Contains(r.RoleName)).Select(r => r.UserId).Distinct().ToListAsync();
        var privileged = await db.UserRoles.Join(db.Roles, ur => ur.RoleId, role => role.Id, (ur, role) => new { ur.UserId, role.Name })
            .Where(x => allIds.Contains(x.UserId) && x.Name == "Admin").Select(x => x.UserId).Distinct().ToListAsync();
        var allowed = eligible.Concat(privileged).ToHashSet();
        if (allIds.Any(id => !allowed.Contains(id)))
            return BadRequest(new { message = "تأییدکننده باید مدیر، جانشین یا سرپرست واحد یا مدیر کل سامانه باشد." });

        for (var index = 0; index < normalized.Count; index++)
        {
            var stage = normalized[index];
            foreach (var approverId in stage.Ids)
                db.LetterApprovalSteps.Add(new LetterApprovalStep { LetterId = letterId, Sequence = index + 1, Mode = stage.Mode, RequiredApprovals = stage.Required, ApproverId = approverId });
        }
        db.LetterActions.Add(new LetterAction { LetterId = letterId, ActorId = UserId, Action = "ApprovalSubmitted", Note = request.Note?.Trim() });
        await db.SaveChangesAsync();
        foreach (var approverId in normalized[0].Ids)
            NotificationsController.Add(db, approverId, "درخواست تأیید نامه", $"نامه «{letter.Subject}» برای تأیید شما ارسال شده است.", "LetterApproval", letterId.ToString());
        await db.SaveChangesAsync();
        await audit.WriteAsync("LetterApprovalSubmitted", "OfficeLetter", letterId.ToString());
        return Ok(new { message = "گردش چندمرحله‌ای تأیید ثبت شد.", stages = normalized.Count, approvers = allIds.Count });
    }

    [HttpGet("~/api/approvals/pending")]
    public async Task<IActionResult> Pending()
    {
        var next = db.LetterApprovalSteps.Where(x => x.Decision == "Pending" &&
            !db.LetterApprovalSteps.Any(previous => previous.LetterId == x.LetterId && previous.Sequence < x.Sequence &&
                (previous.Mode == "Sequential" ? previous.Decision != "Approved" :
                    db.LetterApprovalSteps.Count(member => member.LetterId == previous.LetterId && member.Sequence == previous.Sequence && member.Decision == "Approved") < previous.RequiredApprovals)));
        var rows = await next.Where(x => x.ApproverId == UserId).Include(x => x.Letter)
            .Select(x => new { x.Id, x.LetterId, LetterNumber = x.Letter!.Number, Subject = x.Letter.Subject, x.Sequence, x.CreatedAtUtc }).ToListAsync();
        return Ok(rows);
    }

    [HttpPost("{stepId:guid}/approve")]
    public Task<IActionResult> Approve(Guid letterId, Guid stepId, DecisionRequest request) => Decide(letterId, stepId, "Approved", request.Comment);

    [HttpPost("{stepId:guid}/reject")]
    public Task<IActionResult> Reject(Guid letterId, Guid stepId, DecisionRequest request) => Decide(letterId, stepId, "Rejected", request.Comment);

    private async Task<IActionResult> Decide(Guid letterId, Guid stepId, string decision, string comment)
    {
        if (string.IsNullOrWhiteSpace(comment)) return BadRequest(new { message = "ثبت توضیح تصمیم الزامی است." });
        var step = await db.LetterApprovalSteps.Include(x => x.Letter).FirstOrDefaultAsync(x => x.Id == stepId && x.LetterId == letterId);
        if (step is null) return NotFound();
        if (step.ApproverId != UserId && !IsAdmin) return Forbid();
        if (step.Decision != "Pending") return Conflict(new { message = "این مرحله قبلاً تعیین تکلیف شده است." });
        var previousPending = await db.LetterApprovalSteps.AnyAsync(previous => previous.LetterId == letterId && previous.Sequence < step.Sequence &&
            (previous.Mode == "Sequential" ? previous.Decision != "Approved" :
                db.LetterApprovalSteps.Count(member => member.LetterId == previous.LetterId && member.Sequence == previous.Sequence && member.Decision == "Approved") < previous.RequiredApprovals));
        if (previousPending) return Conflict(new { message = "ابتدا باید مراحل قبلی تأیید شوند." });
        step.Decision = decision; step.Comment = comment.Trim(); step.DecidedAtUtc = DateTime.UtcNow;
        db.LetterActions.Add(new LetterAction { LetterId = letterId, ActorId = UserId, Action = decision == "Approved" ? "ApprovalApproved" : "ApprovalRejected", Note = comment.Trim() });
        await db.SaveChangesAsync();
        if (decision == "Rejected") {
            var pending = await db.LetterApprovalSteps.Where(x => x.LetterId == letterId && x.Decision == "Pending").ToListAsync();
            foreach (var item in pending) { item.Decision = "Cancelled"; item.Comment = "درخواست در یکی از مراحل رد شده است."; item.DecidedAtUtc = DateTime.UtcNow; }
            await db.SaveChangesAsync();
        } else if (step.Mode == "Parallel") {
            var group = await db.LetterApprovalSteps.Where(x => x.LetterId == letterId && x.Sequence == step.Sequence).ToListAsync();
            var approvedCount = group.Count(x => x.Decision == "Approved");
            if (approvedCount >= step.RequiredApprovals) {
                foreach (var remaining in group.Where(x => x.Decision == "Pending")) { remaining.Decision = "Cancelled"; remaining.Comment = "حدنصاب تأیید گروه حاصل شد."; remaining.DecidedAtUtc = DateTime.UtcNow; }
                var nextSequence = await db.LetterApprovalSteps.Where(x => x.LetterId == letterId && x.Sequence > step.Sequence && x.Decision == "Pending").MinAsync(x => (int?)x.Sequence);
                if (nextSequence is not null) {
                    var nextApprovers = await db.LetterApprovalSteps.Where(x => x.LetterId == letterId && x.Sequence == nextSequence && x.Decision == "Pending").Select(x => x.ApproverId).ToListAsync();
                    foreach (var approverId in nextApprovers) NotificationsController.Add(db, approverId, "درخواست تأیید نامه", $"نوبت تأیید نامه «{step.Letter!.Subject}» به شما رسیده است.", "LetterApproval", letterId.ToString());
                }
            }
            await db.SaveChangesAsync();
        } else {
            var nextSequence = await db.LetterApprovalSteps.Where(x => x.LetterId == letterId && x.Sequence > step.Sequence && x.Decision == "Pending").MinAsync(x => (int?)x.Sequence);
            if (nextSequence is not null) {
                var nextApprovers = await db.LetterApprovalSteps.Where(x => x.LetterId == letterId && x.Sequence == nextSequence && x.Decision == "Pending").Select(x => x.ApproverId).ToListAsync();
                foreach (var approverId in nextApprovers) NotificationsController.Add(db, approverId, "درخواست تأیید نامه", $"نوبت تأیید نامه «{step.Letter!.Subject}» به شما رسیده است.", "LetterApproval", letterId.ToString());
            }
            await db.SaveChangesAsync();
        }
        await audit.WriteAsync($"Letter{decision}", "LetterApprovalStep", step.Id.ToString());
        return Ok(new { message = decision == "Approved" ? "مرحله تأیید شد." : "نامه رد شد.", decision });
    }

    private async Task<bool> CanSeeLetter(Guid letterId) => IsAdmin || await db.Letters.AnyAsync(x => x.Id == letterId &&
        (x.CreatedById == UserId || x.AssignedToId == UserId));
}
