using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Ashkan.Office.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
namespace Ashkan.Office.Api.Services;
public sealed class TokenService(IConfiguration config, UserManager<AppUser> users, RoleManager<IdentityRole<Guid>> roles) {
    public async Task<(string Access, string Refresh, DateTime Expires)> CreateAsync(AppUser user) {
        var s = config.GetSection("Jwt");
        var expires = DateTime.UtcNow.AddMinutes(s.GetValue("AccessTokenMinutes", 20));
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()), new(JwtRegisteredClaimNames.Email, user.Email ?? ""),
            new(ClaimTypes.Name, user.DisplayName), new("personnel_code", user.PersonnelCode) };
        var userRoles = await users.GetRolesAsync(user);
        claims.AddRange(userRoles.Select(r => new Claim(ClaimTypes.Role, r)));
        foreach (var roleName in userRoles)
        {
            var role = await roles.FindByNameAsync(roleName);
            if (role is null) continue;
            var roleClaims = await roles.GetClaimsAsync(role);
            claims.AddRange(roleClaims.Where(c => c.Type == "permission")
                .Select(c => new Claim("permission", c.Value)));
        }
        var userClaims = await users.GetClaimsAsync(user);
        claims.AddRange(userClaims.Where(c => c.Type == "permission")
            .Where(c => !claims.Any(existing => existing.Type == c.Type && existing.Value == c.Value)));
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(s["Key"]!));
        var token = new JwtSecurityToken(s["Issuer"], s["Audience"], claims, expires: expires,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(token),
            Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)), expires);
    }
    public static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
