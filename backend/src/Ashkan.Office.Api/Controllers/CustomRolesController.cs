using Ashkan.Office.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Office.Api.Controllers;

[ApiController, Authorize(Policy = "AdminOnly"), Route("api/admin/roles")]
public sealed class CustomRolesController(
    RoleManager<IdentityRole<Guid>> roles,
    OfficeDbContext db) : ControllerBase
{
    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
        { "Admin", "Employee", "Manager" };

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCustomRoleRequest request)
    {
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length is < 3 or > 50)
            return BadRequest(new { message = "نام نقش باید بین ۳ تا ۵۰ کاراکتر باشد." });
        if (Reserved.Contains(name))
            return BadRequest(new { message = "این نام برای نقش سیستمی رزرو شده است." });
        if (await roles.RoleExistsAsync(name))
            return Conflict(new { message = "نقشی با این نام وجود دارد." });

        var result = await roles.CreateAsync(new IdentityRole<Guid>(name) { NormalizedName = name.ToUpperInvariant() });
        if (!result.Succeeded)
            return BadRequest(new { errors = result.Errors.Select(x => x.Description) });
        return Created($"/api/role-permissions", new { name });
    }

    [HttpDelete("{roleName}")]
    public async Task<IActionResult> Delete(string roleName)
    {
        if (Reserved.Contains(roleName))
            return BadRequest(new { message = "حذف نقش‌های سیستمی مجاز نیست." });
        var role = await roles.FindByNameAsync(roleName);
        if (role is null) return NotFound();
        var inUse = await db.UserRoles.AnyAsync(x => x.RoleId == role.Id);
        if (inUse)
            return Conflict(new { message = "این نقش به کاربران اختصاص دارد؛ ابتدا نقش کاربران را تغییر دهید." });
        var result = await roles.DeleteAsync(role);
        if (!result.Succeeded)
            return BadRequest(new { errors = result.Errors.Select(x => x.Description) });
        return NoContent();
    }
}

public sealed record CreateCustomRoleRequest(string? Name);
