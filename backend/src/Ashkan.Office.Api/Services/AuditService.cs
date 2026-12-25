using System.Security.Claims;
using Ashkan.Office.Api.Data;
using Ashkan.Office.Api.Models;
namespace Ashkan.Office.Api.Services;
public sealed class AuditService(OfficeDbContext db, IHttpContextAccessor accessor) {
    public async Task WriteAsync(string action, string entity, string? entityId = null) {
        var ctx = accessor.HttpContext;
        var rawId = ctx?.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? ctx?.User.FindFirstValue("sub");
        db.AuditLogs.Add(new AuditLog { UserId = Guid.TryParse(rawId, out var id) ? id : null,
            Action = action, EntityName = entity, EntityId = entityId,
            IpAddress = ctx?.Connection.RemoteIpAddress?.ToString() });
        await db.SaveChangesAsync();
    }
}
