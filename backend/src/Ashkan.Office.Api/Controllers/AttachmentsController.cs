using System.Security.Claims;
using Ashkan.Office.Api.Data;
using Ashkan.Office.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Office.Api.Controllers;

[ApiController, Authorize, Route("api/letters/{letterId:guid}/attachments")]
public sealed class AttachmentsController(OfficeDbContext db, IWebHostEnvironment env) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private bool IsPrivileged => User.IsInRole("Admin") || User.IsInRole("Manager");
    private IQueryable<OfficeLetter> VisibleLetters() => IsPrivileged
        ? db.Letters
        : db.Letters.Where(x => x.CreatedById == UserId || x.AssignedToId == UserId ||
            (x.AssignedDepartmentId != null && db.Users.Any(u => u.Id == UserId &&
            (u.DepartmentId == x.AssignedDepartmentId || db.UserDepartmentMemberships.Any(m => m.UserId == UserId && m.DepartmentId == x.AssignedDepartmentId)))));

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".pdf", ".png", ".jpg", ".jpeg", ".docx", ".xlsx", ".txt" };
    private const long MaxFileSize = 15 * 1024 * 1024;

    [HttpGet]
    public async Task<IActionResult> List(Guid letterId)
    {
        if (!await VisibleLetters().AnyAsync(x => x.Id == letterId)) return NotFound();
        var files = await db.LetterAttachments.AsNoTracking().Where(x => x.LetterId == letterId)
            .OrderByDescending(x => x.UploadedAtUtc)
            .Select(x => new { x.Id, x.OriginalFileName, x.ContentType, x.SizeBytes, x.UploadedAtUtc, UploadedBy = x.UploadedBy!.DisplayName })
            .ToListAsync();
        return Ok(files);
    }

    [HttpPost]
    [RequestSizeLimit(MaxFileSize + 1024 * 1024)]
    public async Task<IActionResult> Upload(Guid letterId, IFormFile file)
    {
        if (!await VisibleLetters().AnyAsync(x => x.Id == letterId)) return NotFound();
        if (file is null || file.Length == 0) return BadRequest(new { message = "فایل خالی است." });
        if (file.Length > MaxFileSize) return BadRequest(new { message = "حداکثر حجم مجاز فایل ۱۵ مگابایت است." });
        var extension = Path.GetExtension(Path.GetFileName(file.FileName));
        if (!AllowedExtensions.Contains(extension)) return BadRequest(new { message = "فرمت فایل مجاز نیست." });

        var safeOriginalName = Path.GetFileName(file.FileName);
        var storedName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var root = Path.Combine(env.ContentRootPath, "App_Data", "letter-attachments");
        Directory.CreateDirectory(root);
        var destination = Path.Combine(root, storedName);
        await using (var stream = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            await file.CopyToAsync(stream);

        var record = new LetterAttachment { LetterId = letterId, UploadedById = UserId,
            OriginalFileName = safeOriginalName, StoredFileName = storedName,
            ContentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
            SizeBytes = file.Length };
        db.LetterAttachments.Add(record);
        db.AuditLogs.Add(new AuditLog { UserId = UserId, Action = "AttachmentUploaded", EntityName = "Letter", EntityId = letterId.ToString(), IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() });
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(List), new { letterId }, new { record.Id, record.OriginalFileName, record.SizeBytes, record.UploadedAtUtc });
    }

    [HttpGet("{attachmentId:guid}/download")]
    public async Task<IActionResult> Download(Guid letterId, Guid attachmentId)
    {
        if (!await VisibleLetters().AnyAsync(x => x.Id == letterId)) return NotFound();
        var file = await db.LetterAttachments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == attachmentId && x.LetterId == letterId);
        if (file is null) return NotFound();
        var root = Path.GetFullPath(Path.Combine(env.ContentRootPath, "App_Data", "letter-attachments"));
        var path = Path.GetFullPath(Path.Combine(root, file.StoredFileName));
        if (!path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal)) return NotFound();
        if (!System.IO.File.Exists(path)) return NotFound();
        return PhysicalFile(path, file.ContentType, file.OriginalFileName);
    }

    [HttpDelete("{attachmentId:guid}")]
    public async Task<IActionResult> Delete(Guid letterId, Guid attachmentId)
    {
        var file = await db.LetterAttachments.FirstOrDefaultAsync(x => x.Id == attachmentId && x.LetterId == letterId);
        if (file is null || !await VisibleLetters().AnyAsync(x => x.Id == letterId)) return NotFound();
        if (!IsPrivileged && file.UploadedById != UserId) {
            var letterDepartment = await db.Letters.Where(x => x.Id == letterId).Select(x => x.AssignedDepartmentId).FirstOrDefaultAsync();
            var canManageDepartment = letterDepartment is Guid departmentId && await db.DepartmentUserRoles.AnyAsync(r =>
                r.UserId == UserId && r.DepartmentId == departmentId &&
                (r.RoleName == "DepartmentManager" || r.RoleName == "DeputyManager" || r.RoleName == "Supervisor"));
            if (!canManageDepartment) return Forbid();
        }
        var path = Path.Combine(env.ContentRootPath, "App_Data", "letter-attachments", file.StoredFileName);
        db.LetterAttachments.Remove(file);
        db.AuditLogs.Add(new AuditLog { UserId = UserId, Action = "AttachmentDeleted", EntityName = "Letter", EntityId = letterId.ToString(), IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() });
        await db.SaveChangesAsync();
        if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
        return NoContent();
    }
}
