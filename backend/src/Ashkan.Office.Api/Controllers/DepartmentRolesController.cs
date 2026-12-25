using System.Security.Claims;
using Ashkan.Office.Api.Data;
using Ashkan.Office.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Office.Api.Controllers;

[ApiController, Authorize(Policy = "Users.Manage"), Route("api/departments/{departmentId:guid}/members/{userId:guid}/role")]
public sealed class DepartmentRolesController(OfficeDbContext db) : ControllerBase
{
    private static readonly string[] AllowedRoles = ["DepartmentManager", "DeputyManager", "Supervisor", "Member", "Viewer"];

    [HttpGet]
    public async Task<IActionResult> Get(Guid departmentId, Guid userId)
    {
        var assignment = await db.DepartmentUserRoles.AsNoTracking()
            .Where(x => x.DepartmentId == departmentId && x.UserId == userId)
            .Select(x => new { x.DepartmentId, x.UserId, x.RoleName, x.AssignedAtUtc, x.AssignedById })
            .FirstOrDefaultAsync();
        return assignment is null ? NotFound() : Ok(assignment);
    }

    [HttpPut]
    public async Task<IActionResult> Set(Guid departmentId, Guid userId, [FromBody] SetDepartmentRoleRequest request)
    {
        var role = request.RoleName?.Trim();
        if (string.IsNullOrWhiteSpace(role) || !AllowedRoles.Contains(role, StringComparer.Ordinal))
            return BadRequest(new { message = "نقش واحد نامعتبر است.", allowedRoles = AllowedRoles });
        if (!await db.Departments.AnyAsync(x => x.Id == departmentId) || !await db.Users.AnyAsync(x => x.Id == userId && x.IsActive))
            return NotFound(new { message = "کاربر فعال یا واحد سازمانی پیدا نشد." });
        var isMember = await db.UserDepartmentMemberships.AnyAsync(x => x.UserId == userId && x.DepartmentId == departmentId)
            || await db.Users.AnyAsync(x => x.Id == userId && x.DepartmentId == departmentId);
        if (!isMember) return BadRequest(new { message = "ابتدا کاربر را عضو این واحد کنید." });
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(actor, out var actorId)) return Unauthorized();
        var item = await db.DepartmentUserRoles.FindAsync(userId, departmentId);
        if (item is null) db.DepartmentUserRoles.Add(new DepartmentUserRole { UserId = userId, DepartmentId = departmentId, RoleName = role, AssignedById = actorId });
        else { item.RoleName = role; item.AssignedById = actorId; item.AssignedAtUtc = DateTime.UtcNow; }
        await db.SaveChangesAsync();
        return Ok(new { userId, departmentId, roleName = role });
    }

    [HttpDelete]
    public async Task<IActionResult> Remove(Guid departmentId, Guid userId)
    {
        var item = await db.DepartmentUserRoles.FindAsync(userId, departmentId);
        if (item is null) return NotFound();
        db.DepartmentUserRoles.Remove(item);
        await db.SaveChangesAsync();
        return NoContent();
    }
}

public sealed record SetDepartmentRoleRequest(string RoleName);
