using System.Security.Claims;
using Ashkan.Office.Api.Data;
using Ashkan.Office.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Office.Api.Controllers;

[ApiController, Authorize, Route("api/notifications")]
public sealed class NotificationsController(OfficeDbContext db) : ControllerBase
{
    private Guid UserId => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : Guid.Empty;

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 50);
        var q = db.Notifications.AsNoTracking().Where(x => x.UserId == UserId);
        var unread = await q.CountAsync(x => !x.IsRead);
        var total = await q.CountAsync();
        var items = await q.OrderByDescending(x => x.CreatedAtUtc).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new { x.Id, x.Title, x.Message, x.Category, x.EntityId, x.IsRead, x.CreatedAtUtc, x.ReadAtUtc }).ToListAsync();
        return Ok(new { total, unread, page, pageSize, items });
    }

    [HttpPatch("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id)
    {
        var item = await db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == UserId);
        if (item is null) return NotFound();
        if (!item.IsRead) { item.IsRead = true; item.ReadAtUtc = DateTime.UtcNow; await db.SaveChangesAsync(); }
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead()
    {
        await db.Notifications.Where(x => x.UserId == UserId && !x.IsRead)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.IsRead, true).SetProperty(x => x.ReadAtUtc, DateTime.UtcNow));
        return NoContent();
    }

    internal static void Add(OfficeDbContext db, Guid userId, string title, string message, string category, string? entityId = null)
    {
        if (userId == Guid.Empty) return;
        db.Notifications.Add(new OfficeNotification { UserId = userId, Title = title, Message = message, Category = category, EntityId = entityId });
    }
}
