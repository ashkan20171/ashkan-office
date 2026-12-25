using System.Security.Claims;
using System.Text.Json;
using Ashkan.Office.Api.Data;
using Ashkan.Office.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Office.Api.Controllers;

[ApiController, Authorize, Route("api/approval-templates")]
public sealed class ApprovalWorkflowTemplatesController(OfficeDbContext db) : ControllerBase
{
    private Guid UserId => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : Guid.Empty;
    private bool IsAdmin => User.IsInRole("Admin");
    public sealed record StageTemplate(List<Guid> ApproverIds, string Mode = "Sequential", int? RequiredApprovals = null);
    public sealed record SaveTemplateRequest(string Name, List<Guid>? ApproverIds, string? Note, List<StageTemplate>? Stages = null);

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var rows = await db.ApprovalWorkflowTemplates.AsNoTracking().Where(x => x.OwnerId == UserId || IsAdmin).OrderBy(x => x.Name).ToListAsync();
        return Ok(rows.Select(x => new { x.Id, x.Name, ApproverIds = JsonSerializer.Deserialize<List<Guid>>(x.ApproverIdsJson) ?? [], Stages = ReadStages(x.WorkflowStagesJson), x.Note, x.CreatedAtUtc }));
    }

    [HttpPost]
    public async Task<IActionResult> Create(SaveTemplateRequest request)
    {
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 120) return BadRequest(new { message = "نام الگو باید بین ۱ تا ۱۲۰ نویسه باشد." });
        var stages = request.Stages is { Count: > 0 } ? request.Stages : [new StageTemplate(request.ApproverIds ?? [])];
        if (stages.Count > 10 || stages.Any(s => s.ApproverIds is null || s.ApproverIds.Count is < 1 or > 10 || (s.Mode != "Sequential" && s.Mode != "Parallel") || (s.Mode == "Sequential" && s.ApproverIds.Count != 1) || (s.Mode == "Parallel" && (s.RequiredApprovals is null or < 1 || s.RequiredApprovals > s.ApproverIds.Count))))
            return BadRequest(new { message = "ساختار مراحل الگو معتبر نیست؛ حداکثر ۱۰ مرحله و حدنصاب معتبر لازم است." });
        var ids = stages.SelectMany(x => x.ApproverIds).ToList();
        if (ids.Count > 30 || ids.Distinct().Count() != ids.Count) return BadRequest(new { message = "تأییدکنندگان باید یکتا و حداکثر ۳۰ نفر باشند." });
        if (await db.ApprovalWorkflowTemplates.AnyAsync(x => x.OwnerId == UserId && x.Name == name)) return Conflict(new { message = "الگویی با این نام قبلاً ذخیره شده است." });
        var active = await db.Users.Where(x => ids.Contains(x.Id) && x.IsActive).Select(x => x.Id).ToListAsync();
        var eligible = await db.DepartmentUserRoles.Where(x => ids.Contains(x.UserId) && new[] { "DepartmentManager", "DeputyManager", "Supervisor" }.Contains(x.RoleName)).Select(x => x.UserId).Distinct().ToListAsync();
        var admins = await (from ur in db.UserRoles join role in db.Roles on ur.RoleId equals role.Id where ids.Contains(ur.UserId) && role.Name == "Admin" select ur.UserId).Distinct().ToListAsync();
        var allowed = eligible.Concat(admins).ToHashSet();
        if (active.Count != ids.Count || ids.Any(x => !allowed.Contains(x))) return BadRequest(new { message = "تمام تأییدکنندگان باید فعال و دارای نقش مجاز سازمانی باشند." });
        var entity = new ApprovalWorkflowTemplate { OwnerId = UserId, Name = name, ApproverIdsJson = JsonSerializer.Serialize(ids), WorkflowStagesJson = JsonSerializer.Serialize(stages), Note = request.Note?.Trim() };
        db.ApprovalWorkflowTemplates.Add(entity); await db.SaveChangesAsync();
        return CreatedAtAction(nameof(List), new { id = entity.Id }, new { entity.Id, entity.Name, ApproverIds = ids, Stages = stages, entity.Note, entity.CreatedAtUtc });
    }


    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, SaveTemplateRequest request)
    {
        var item = await db.ApprovalWorkflowTemplates.FirstOrDefaultAsync(x => x.Id == id && (x.OwnerId == UserId || IsAdmin));
        if (item is null) return NotFound();
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 120) return BadRequest(new { message = "نام الگو باید بین ۱ تا ۱۲۰ نویسه باشد." });
        var stages = request.Stages is { Count: > 0 } ? request.Stages : [new StageTemplate(request.ApproverIds ?? [])];
        if (stages.Count > 10 || stages.Any(s => s.ApproverIds is null || s.ApproverIds.Count is < 1 or > 10 || (s.Mode != "Sequential" && s.Mode != "Parallel") || (s.Mode == "Sequential" && s.ApproverIds.Count != 1) || (s.Mode == "Parallel" && (s.RequiredApprovals is null or < 1 || s.RequiredApprovals > s.ApproverIds.Count))))
            return BadRequest(new { message = "ساختار مراحل الگو معتبر نیست؛ حداکثر ۱۰ مرحله و حدنصاب معتبر لازم است." });
        var ids = stages.SelectMany(x => x.ApproverIds).ToList();
        if (ids.Count > 30 || ids.Distinct().Count() != ids.Count) return BadRequest(new { message = "تأییدکنندگان باید یکتا و حداکثر ۳۰ نفر باشند." });
        if (await db.ApprovalWorkflowTemplates.AnyAsync(x => x.OwnerId == item.OwnerId && x.Id != id && x.Name == name)) return Conflict(new { message = "الگویی با این نام قبلاً ذخیره شده است." });
        var active = await db.Users.Where(x => ids.Contains(x.Id) && x.IsActive).Select(x => x.Id).ToListAsync();
        var eligible = await db.DepartmentUserRoles.Where(x => ids.Contains(x.UserId) && new[] { "DepartmentManager", "DeputyManager", "Supervisor" }.Contains(x.RoleName)).Select(x => x.UserId).Distinct().ToListAsync();
        var admins = await (from ur in db.UserRoles join role in db.Roles on ur.RoleId equals role.Id where ids.Contains(ur.UserId) && role.Name == "Admin" select ur.UserId).Distinct().ToListAsync();
        var allowed = eligible.Concat(admins).ToHashSet();
        if (active.Count != ids.Count || ids.Any(x => !allowed.Contains(x))) return BadRequest(new { message = "تمام تأییدکنندگان باید فعال و دارای نقش مجاز سازمانی باشند." });
        db.ApprovalWorkflowTemplateVersions.Add(new ApprovalWorkflowTemplateVersion {
            TemplateId = item.Id, VersionNumber = await db.ApprovalWorkflowTemplateVersions
                .Where(x => x.TemplateId == item.Id).Select(x => (int?)x.VersionNumber).MaxAsync() is int max ? max + 1 : 1,
            Name = item.Name, ApproverIdsJson = item.ApproverIdsJson,
            WorkflowStagesJson = item.WorkflowStagesJson, Note = item.Note,
            ChangedById = UserId, ChangeType = "Updated"
        });
        item.Name = name;
        item.ApproverIdsJson = JsonSerializer.Serialize(ids);
        item.WorkflowStagesJson = JsonSerializer.Serialize(stages);
        item.Note = request.Note?.Trim();
        await db.SaveChangesAsync();
        return Ok(new { item.Id, item.Name, ApproverIds = ids, Stages = stages, item.Note, item.CreatedAtUtc });
    }

    [HttpGet("{id:guid}/versions")]
    public async Task<IActionResult> Versions(Guid id)
    {
        var item = await db.ApprovalWorkflowTemplates.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && (x.OwnerId == UserId || IsAdmin));
        if (item is null) return NotFound();
        var rows = await db.ApprovalWorkflowTemplateVersions.AsNoTracking()
            .Where(x => x.TemplateId == id).OrderByDescending(x => x.VersionNumber).ToListAsync();
        var versions = rows.Select(x => new { x.Id, x.VersionNumber, x.Name, x.Note, x.ChangeType, x.CreatedAtUtc,
            ApproverIds = JsonSerializer.Deserialize<List<Guid>>(x.ApproverIdsJson) ?? [],
            Stages = ReadStages(x.WorkflowStagesJson) });
        return Ok(versions);
    }

    [HttpPost("{id:guid}/versions/{versionId:guid}/restore")]
    public async Task<IActionResult> Restore(Guid id, Guid versionId)
    {
        var item = await db.ApprovalWorkflowTemplates.FirstOrDefaultAsync(x => x.Id == id && (x.OwnerId == UserId || IsAdmin));
        if (item is null) return NotFound();
        var version = await db.ApprovalWorkflowTemplateVersions.FirstOrDefaultAsync(x => x.Id == versionId && x.TemplateId == id);
        if (version is null) return NotFound(new { message = "نسخه موردنظر پیدا نشد." });
        var restoredIds = JsonSerializer.Deserialize<List<Guid>>(version.ApproverIdsJson) ?? [];
        var active = await db.Users.Where(x => restoredIds.Contains(x.Id) && x.IsActive).Select(x => x.Id).ToListAsync();
        var eligible = await db.DepartmentUserRoles.Where(x => restoredIds.Contains(x.UserId) && new[] { "DepartmentManager", "DeputyManager", "Supervisor" }.Contains(x.RoleName)).Select(x => x.UserId).Distinct().ToListAsync();
        var admins = await (from ur in db.UserRoles join role in db.Roles on ur.RoleId equals role.Id where restoredIds.Contains(ur.UserId) && role.Name == "Admin" select ur.UserId).Distinct().ToListAsync();
        var allowed = eligible.Concat(admins).ToHashSet();
        if (active.Count != restoredIds.Count || restoredIds.Any(x => !allowed.Contains(x)))
            return Conflict(new { message = "این نسخه شامل تأییدکننده غیرفعال یا فاقد دسترسی مجاز است و قابل بازیابی نیست." });
        var next = (await db.ApprovalWorkflowTemplateVersions.Where(x => x.TemplateId == id).Select(x => (int?)x.VersionNumber).MaxAsync() ?? 0) + 1;
        db.ApprovalWorkflowTemplateVersions.Add(new ApprovalWorkflowTemplateVersion {
            TemplateId = id, VersionNumber = next, Name = item.Name,
            ApproverIdsJson = item.ApproverIdsJson, WorkflowStagesJson = item.WorkflowStagesJson,
            Note = item.Note, ChangedById = UserId, ChangeType = "BeforeRestore"
        });
        item.Name = version.Name; item.ApproverIdsJson = version.ApproverIdsJson;
        item.WorkflowStagesJson = version.WorkflowStagesJson; item.Note = version.Note;
        await db.SaveChangesAsync();
        return Ok(new { item.Id, item.Name, Stages = ReadStages(item.WorkflowStagesJson), item.Note, RestoredFromVersion = version.VersionNumber });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var item = await db.ApprovalWorkflowTemplates.FirstOrDefaultAsync(x => x.Id == id && (x.OwnerId == UserId || IsAdmin));
        if (item is null) return NotFound();
        db.ApprovalWorkflowTemplates.Remove(item); await db.SaveChangesAsync(); return NoContent();
    }

    private static List<StageTemplate> ReadStages(string json) { try { return JsonSerializer.Deserialize<List<StageTemplate>>(json) ?? []; } catch { return []; } }
}
