using System.Globalization;
using System.Text;
using Ashkan.Office.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Office.Api.Controllers;

[ApiController, Authorize(Policy = "Reports.Read"), Route("api/reports")]
public sealed class ReportsController(OfficeDbContext db) : ControllerBase
{
    // Spreadsheet-compatible UTF-8 CSV. Values are escaped and formula-prefixed cells are neutralized.
    [HttpGet("letters.csv")]
    public async Task<IActionResult> LettersCsv([FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, CancellationToken ct)
    {
        var query = db.Letters.AsNoTracking().Include(x => x.CreatedBy).Include(x => x.AssignedTo).Include(x => x.AssignedDepartment).AsQueryable();
        if (fromUtc.HasValue) query = query.Where(x => x.CreatedAtUtc >= DateTime.SpecifyKind(fromUtc.Value, DateTimeKind.Utc));
        if (toUtc.HasValue) query = query.Where(x => x.CreatedAtUtc < DateTime.SpecifyKind(toUtc.Value.AddDays(1), DateTimeKind.Utc));
        var rows = await query.OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct);
        var csv = new StringBuilder("Number,Subject,Type,Status,Priority,CreatedBy,AssignedTo,Department,CreatedAtUtc\r\n");
        foreach (var x in rows)
            csv.AppendJoin(',', new[] { x.Number, x.Subject, x.Type.ToString(), x.Status.ToString(), x.Priority.ToString(), x.CreatedBy?.DisplayName ?? "", x.AssignedTo?.DisplayName ?? "", x.AssignedDepartment?.Name ?? "", x.CreatedAtUtc.ToString("O", CultureInfo.InvariantCulture) }.Select(Csv));
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(), "text/csv; charset=utf-8", $"ashkan-letters-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    [HttpGet("tasks.csv")]
    public async Task<IActionResult> TasksCsv([FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, CancellationToken ct)
    {
        var query = db.Tasks.AsNoTracking().Include(x => x.CreatedBy).Include(x => x.AssignedTo).AsQueryable();
        if (fromUtc.HasValue) query = query.Where(x => x.CreatedAtUtc >= DateTime.SpecifyKind(fromUtc.Value, DateTimeKind.Utc));
        if (toUtc.HasValue) query = query.Where(x => x.CreatedAtUtc < DateTime.SpecifyKind(toUtc.Value.AddDays(1), DateTimeKind.Utc));
        var rows = await query.OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct);
        var csv = new StringBuilder("Title,Status,Progress,Priority,CreatedBy,AssignedTo,DueAtUtc,CreatedAtUtc\r\n");
        foreach (var x in rows)
            csv.AppendJoin(',', new[] { x.Title, x.Status.ToString(), x.Progress.ToString(CultureInfo.InvariantCulture), x.Priority.ToString(), x.CreatedBy?.DisplayName ?? "", x.AssignedTo?.DisplayName ?? "", x.DueAtUtc?.ToString("O", CultureInfo.InvariantCulture) ?? "", x.CreatedAtUtc.ToString("O", CultureInfo.InvariantCulture) }.Select(Csv));
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(), "text/csv; charset=utf-8", $"ashkan-tasks-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    private static string Csv(string? value)
    {
        var safe = value ?? "";
        if (safe.Length > 0 && "=+-@\t\r".Contains(safe[0])) safe = "'" + safe;
        return "\"" + safe.Replace("\"", "\"\"") + "\"";
    }
}
