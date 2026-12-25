using System.Security.Claims;
using Ashkan.Office.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Ashkan.Office.Api.Controllers;

[ApiController, Authorize(Policy = "Users.Manage"), Route("api/users/{userId:guid}/permissions")]
public sealed class UserPermissionsController(UserManager<AppUser> users) : ControllerBase
{
    private static readonly string[] Catalog =
    [
        "Reports.Read", "Users.Manage", "Departments.Manage",
        "Letters.Manage", "Tasks.Manage"
    ];

    [HttpGet]
    public async Task<IActionResult> Get(Guid userId)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null) return NotFound(new { message = "کاربر موردنظر یافت نشد." });
        var roles = await users.GetRolesAsync(user);
        var direct = (await users.GetClaimsAsync(user))
            .Where(x => x.Type == "permission").Select(x => x.Value).Distinct().Order().ToArray();
        return Ok(new { userId, roles, catalog = Catalog, directPermissions = direct });
    }

    [HttpPut]
    public async Task<IActionResult> Replace(Guid userId, [FromBody] ReplaceUserPermissionsRequest request)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null) return NotFound(new { message = "کاربر موردنظر یافت نشد." });
        var roles = await users.GetRolesAsync(user);
        if (roles.Contains("Admin", StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { message = "مجوزهای اختصاصی حساب مدیر اصلی قابل تغییر نیستند." });

        var requested = (request.Permissions ?? []).Distinct(StringComparer.Ordinal).ToArray();
        var invalid = requested.Except(Catalog, StringComparer.Ordinal).ToArray();
        if (invalid.Length > 0)
            return BadRequest(new { message = "مجوز ناشناخته ارسال شده است.", invalid });

        var current = (await users.GetClaimsAsync(user)).Where(x => x.Type == "permission").ToArray();
        foreach (var claim in current)
        {
            var result = await users.RemoveClaimAsync(user, claim);
            if (!result.Succeeded) return BadRequest(new { errors = result.Errors.Select(x => x.Description) });
        }
        foreach (var permission in requested)
        {
            var result = await users.AddClaimAsync(user, new Claim("permission", permission));
            if (!result.Succeeded) return BadRequest(new { errors = result.Errors.Select(x => x.Description) });
        }
        return NoContent();
    }
}

public sealed record ReplaceUserPermissionsRequest(string[]? Permissions);
