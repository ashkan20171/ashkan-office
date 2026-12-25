using Ashkan.Office.Api.Contracts;
using Ashkan.Office.Api.Data;
using Ashkan.Office.Api.Models;
using Ashkan.Office.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace Ashkan.Office.Api.Controllers;
[ApiController, Route("api/auth")]
public sealed class AuthController(OfficeDbContext db, UserManager<AppUser> users, TokenService tokens, AuditService audit) : ControllerBase {
    [AllowAnonymous, HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request) {
        var user = await users.FindByEmailAsync(request.Email);
        if (user is null || !user.IsActive || !await users.CheckPasswordAsync(user, request.Password))
            return Unauthorized(new { message = "ایمیل یا گذرواژه صحیح نیست." });
        var pair = await tokens.CreateAsync(user);
        db.RefreshTokens.Add(new RefreshToken { UserId=user.Id, TokenHash=TokenService.Hash(pair.Refresh),
            ExpiresAtUtc=DateTime.UtcNow.AddDays(14) });
        await db.SaveChangesAsync();
        await audit.WriteAsync("login", "AppUser", user.Id.ToString());
        return Ok(new AuthResponse(pair.Access, pair.Refresh, pair.Expires,
            new UserDto(user.Id, user.Email!, user.DisplayName, user.PersonnelCode, (await users.GetRolesAsync(user)).ToArray(), user.DepartmentId)));
    }
    [AllowAnonymous, HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh(RefreshRequest request) {
        var stored = await db.RefreshTokens.Include(x=>x.User).FirstOrDefaultAsync(x =>
            x.TokenHash==TokenService.Hash(request.RefreshToken) && x.RevokedAtUtc==null && x.ExpiresAtUtc>DateTime.UtcNow);
        if (stored?.User is null || !stored.User.IsActive) return Unauthorized();
        stored.RevokedAtUtc=DateTime.UtcNow;
        var pair=await tokens.CreateAsync(stored.User);
        db.RefreshTokens.Add(new RefreshToken { UserId=stored.UserId, TokenHash=TokenService.Hash(pair.Refresh), ExpiresAtUtc=DateTime.UtcNow.AddDays(14) });
        await db.SaveChangesAsync();
        var u=stored.User;
        return Ok(new AuthResponse(pair.Access,pair.Refresh,pair.Expires,
            new UserDto(u.Id,u.Email!,u.DisplayName,u.PersonnelCode,(await users.GetRolesAsync(u)).ToArray(),u.DepartmentId)));
    }
    [Authorize, HttpPost("logout")]
    public async Task<IActionResult> Logout(RefreshRequest request) {
        var token=await db.RefreshTokens.FirstOrDefaultAsync(x=>x.TokenHash==TokenService.Hash(request.RefreshToken) && x.RevokedAtUtc==null);
        if(token is not null){token.RevokedAtUtc=DateTime.UtcNow;await db.SaveChangesAsync();}
        return NoContent();
    }
    [Authorize, HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me() {
        var user=await users.GetUserAsync(User); if(user is null)return Unauthorized();
        return Ok(new UserDto(user.Id,user.Email!,user.DisplayName,user.PersonnelCode,(await users.GetRolesAsync(user)).ToArray(),user.DepartmentId));
    }
}
