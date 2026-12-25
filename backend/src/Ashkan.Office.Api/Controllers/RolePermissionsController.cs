using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Ashkan.Office.Api.Controllers;

[ApiController, Authorize(Policy = "Users.Manage"), Route("api/role-permissions")]
public sealed class RolePermissionsController(RoleManager<IdentityRole<Guid>> roles) : ControllerBase
{
    private static readonly string[] Catalog =
    [
        "Reports.Read", "Users.Manage", "Departments.Manage",
        "Letters.Manage", "Tasks.Manage"
    ];

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = new List<object>();
        foreach (var role in roles.Roles.OrderBy(x => x.Name))
        {
            var claims = await roles.GetClaimsAsync(role);
            result.Add(new { role = role.Name, permissions = claims.Where(x => x.Type == "permission").Select(x => x.Value).Order().ToArray() });
        }
        return Ok(new { catalog = Catalog, roles = result });
    }

    [HttpPut("{roleName}"), Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Replace(string roleName, [FromBody] ReplaceRolePermissionsRequest request)
    {
        var role = await roles.FindByNameAsync(roleName);
        if (role is null) return NotFound(new { message = "نقش موردنظر یافت نشد." });
        var requested = request.Permissions.Distinct(StringComparer.Ordinal).ToArray();
        var invalid = requested.Except(Catalog, StringComparer.Ordinal).ToArray();
        if (invalid.Length > 0) return BadRequest(new { message = "مجوز ناشناخته ارسال شده است.", invalid });
        if (string.Equals(role.Name, "Admin", StringComparison.OrdinalIgnoreCase) && requested.Length != Catalog.Length)
            return BadRequest(new { message = "برای جلوگیری از قفل‌شدن سامانه، تمام مجوزهای نقش Admin باید حفظ شوند." });

        var current = (await roles.GetClaimsAsync(role)).Where(x => x.Type == "permission").ToArray();
        foreach (var claim in current) await roles.RemoveClaimAsync(role, claim);
        foreach (var permission in requested) await roles.AddClaimAsync(role, new Claim("permission", permission));
        return NoContent();
    }
}

public sealed record ReplaceRolePermissionsRequest(string[] Permissions);
