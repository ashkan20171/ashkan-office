using Ashkan.Office.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ashkan.Office.Api.Controllers;

[ApiController, Authorize(Policy = "AdminOnly"), Route("api/backups")]
public sealed class BackupsController(BackupService backups) : ControllerBase
{
    [HttpGet]
    public IActionResult List()
    {
        var directory = backups.GetBackupDirectory(); Directory.CreateDirectory(directory);
        var items = Directory.EnumerateFiles(directory, "ashkan-office-*")
            .Where(path => path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".db", StringComparison.OrdinalIgnoreCase))
            .Select(path => new FileInfo(path)).OrderByDescending(file => file.CreationTimeUtc)
            .Select(file => new { file.Name, sizeBytes = file.Length, createdAtUtc = file.CreationTimeUtc, format = file.Extension.Equals(".zip", StringComparison.OrdinalIgnoreCase) ? "Full" : "DatabaseOnly" }).ToArray();
        return Ok(items);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        try { return Ok(await backups.CreateAsync("Manual", cancellationToken)); }
        catch (FileNotFoundException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpGet("{fileName}")]
    public IActionResult Download(string fileName)
    {
        var safeName = !string.IsNullOrWhiteSpace(fileName) && string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal);
        var validPrefix = fileName.StartsWith("ashkan-office-", StringComparison.Ordinal);
        var validExtension = fileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) || fileName.EndsWith(".db", StringComparison.OrdinalIgnoreCase);
        if (!safeName || !validPrefix || !validExtension) return BadRequest();
        var path = Path.Combine(backups.GetBackupDirectory(), fileName);
        if (!System.IO.File.Exists(path)) return NotFound();
        var contentType = fileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ? "application/zip" : "application/vnd.sqlite3";
        return PhysicalFile(path, contentType, fileName, enableRangeProcessing: true);
    }
}
