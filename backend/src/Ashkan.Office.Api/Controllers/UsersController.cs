using Ashkan.Office.Api.Contracts;
using Ashkan.Office.Api.Data;
using Ashkan.Office.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace Ashkan.Office.Api.Controllers;
[ApiController, Authorize(Policy="Users.Manage"), Route("api/users")]
public sealed class UsersController(UserManager<AppUser> users, RoleManager<IdentityRole<Guid>> roles, OfficeDbContext db) : ControllerBase {
    [HttpGet] public async Task<IActionResult> GetAll() {
        var result=await db.Users.AsNoTracking().Include(x=>x.Department).OrderBy(x=>x.DisplayName).ToListAsync();
        var rows=new List<object>();
        foreach(var u in result) rows.Add(new {u.Id,u.Email,u.DisplayName,u.PersonnelCode,u.IsActive,u.DepartmentId,Department=u.Department?.Name,Roles=await users.GetRolesAsync(u)});
        return Ok(rows);
    }
    [HttpPost] public async Task<IActionResult> Create(CreateUserRequest r) {
        if(await users.FindByEmailAsync(r.Email) is not null)return Conflict(new{message="ایمیل قبلاً ثبت شده است."});
        if(await db.Users.AnyAsync(x=>x.PersonnelCode==r.PersonnelCode))return Conflict(new{message="کد پرسنلی تکراری است."});
        if(r.DepartmentId is not null && !await db.Departments.AnyAsync(x=>x.Id==r.DepartmentId))return BadRequest();
        if(!await roles.RoleExistsAsync(r.Role)) return BadRequest(new{message="نقش معتبر نیست."});
        var u=new AppUser{UserName=r.Email,Email=r.Email,DisplayName=r.DisplayName,PersonnelCode=r.PersonnelCode,DepartmentId=r.DepartmentId,EmailConfirmed=true};
        if (string.Equals(r.Role, "Admin", StringComparison.OrdinalIgnoreCase) && !User.IsInRole("Admin"))
            return Forbid();
        var result=await users.CreateAsync(u,r.Password);
        if(!result.Succeeded)return BadRequest(new{errors=result.Errors.Select(x=>x.Description)});
        var roleResult=await users.AddToRoleAsync(u,r.Role);
        if(!roleResult.Succeeded)
        {
            await users.DeleteAsync(u);
            return BadRequest(new{errors=roleResult.Errors.Select(x=>x.Description)});
        }
        return Ok(new UserDto(u.Id,u.Email!,u.DisplayName,u.PersonnelCode,[r.Role],u.DepartmentId));
    }
    [HttpPut("{id:guid}")] public async Task<IActionResult> Update(Guid id, UpdateUserRequest r) {
        var u=await users.FindByIdAsync(id.ToString());if(u is null)return NotFound();
        if(r.DepartmentId is not null&&!await db.Departments.AnyAsync(d=>d.Id==r.DepartmentId))return BadRequest(new{message="واحد سازمانی معتبر نیست."});
        if(!await roles.RoleExistsAsync(r.Role))return BadRequest(new{message="نقش معتبر نیست."});
        if (string.Equals(r.Role, "Admin", StringComparison.OrdinalIgnoreCase) && !User.IsInRole("Admin"))
            return Forbid();
        u.DisplayName=r.DisplayName.Trim();u.DepartmentId=r.DepartmentId;
        var updated=await users.UpdateAsync(u);if(!updated.Succeeded)return BadRequest(new{errors=updated.Errors.Select(e=>e.Description)});
        var current=await users.GetRolesAsync(u);var removed=await users.RemoveFromRolesAsync(u,current);if(!removed.Succeeded)return BadRequest();
        var added=await users.AddToRoleAsync(u,r.Role);if(!added.Succeeded)return BadRequest();
        return NoContent();
    }
    [HttpGet("{id:guid}/departments")]
    public async Task<IActionResult> GetDepartments(Guid id) {
        var user = await users.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();
        var memberships = await db.UserDepartmentMemberships.AsNoTracking().Where(x => x.UserId == id)
            .Select(x => new { x.DepartmentId, Department = x.Department!.Name, x.AddedAtUtc }).ToListAsync();
        if (user.DepartmentId is Guid primaryId && !memberships.Any(x => x.DepartmentId == primaryId)) {
            var primary = await db.Departments.Where(x => x.Id == primaryId).Select(x => new { x.Id, x.Name }).FirstOrDefaultAsync();
            if (primary is not null) memberships.Add(new { DepartmentId = primary.Id, Department = primary.Name, AddedAtUtc = user.CreatedAtUtc });
        }
        return Ok(new { primaryDepartmentId = user.DepartmentId, departments = memberships });
    }

    [HttpPut("{id:guid}/departments")]
    public async Task<IActionResult> ReplaceDepartments(Guid id, [FromBody] UserDepartmentsRequest request) {
        var user = await users.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();
        var ids = (request.DepartmentIds ?? []).Distinct().ToArray();
        if (ids.Length > 30) return BadRequest(new { message = "حداکثر ۳۰ واحد برای هر کاربر مجاز است." });
        if (ids.Length > 0 && await db.Departments.CountAsync(d => ids.Contains(d.Id)) != ids.Length)
            return BadRequest(new { message = "یک یا چند واحد سازمانی معتبر نیستند." });
        if (user.DepartmentId is Guid primary && !ids.Contains(primary))
            return BadRequest(new { message = "واحد اصلی کاربر باید در فهرست عضویت‌ها باقی بماند. ابتدا واحد اصلی را از بخش ویرایش کاربر تغییر دهید." });
        var old = await db.UserDepartmentMemberships.Where(x => x.UserId == id).ToListAsync();
        db.UserDepartmentMemberships.RemoveRange(old);
        var actorId = Guid.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var parsed) ? parsed : (Guid?)null;
        foreach (var departmentId in ids) db.UserDepartmentMemberships.Add(new UserDepartmentMembership { UserId = id, DepartmentId = departmentId, AddedById = actorId });
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPatch("{id:guid}/active")] public async Task<IActionResult> SetActive(Guid id,[FromQuery]bool active){
        var u=await users.FindByIdAsync(id.ToString());if(u is null)return NotFound();
        if (u.Id.ToString() == User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value && !active)
            return BadRequest(new { message = "امکان غیرفعال‌کردن حسابی که با آن وارد شده‌اید وجود ندارد." });
        var targetRoles = await users.GetRolesAsync(u);
        if (!active && targetRoles.Contains("Admin", StringComparer.OrdinalIgnoreCase)) {
            var activeAdmins = await db.Users.Where(x => x.IsActive).ToListAsync();
            var adminCount = 0;
            foreach (var candidate in activeAdmins) if ((await users.GetRolesAsync(candidate)).Contains("Admin", StringComparer.OrdinalIgnoreCase)) adminCount++;
            if (adminCount <= 1) return BadRequest(new { message = "غیرفعال‌کردن آخرین مدیر فعال مجاز نیست." });
        }
        u.IsActive=active;var result=await users.UpdateAsync(u);if(!result.Succeeded)return BadRequest(new{errors=result.Errors.Select(x=>x.Description)});return NoContent();
    }

    [HttpPost("{id:guid}/reset-password")]
    public async Task<IActionResult> ResetPassword(Guid id, [FromBody] ResetUserPasswordRequest request) {
        var user = await users.FindByIdAsync(id.ToString());
        if (user is null) return NotFound(new { message = "کاربر موردنظر یافت نشد." });
        var rolesForUser = await users.GetRolesAsync(user);
        if (rolesForUser.Contains("Admin", StringComparer.OrdinalIgnoreCase) && !User.IsInRole("Admin")) return Forbid();
        var token = await users.GeneratePasswordResetTokenAsync(user);
        var result = await users.ResetPasswordAsync(user, token, request.NewPassword);
        if (!result.Succeeded) return BadRequest(new { errors = result.Errors.Select(x => x.Description) });
        return NoContent();
    }
}
