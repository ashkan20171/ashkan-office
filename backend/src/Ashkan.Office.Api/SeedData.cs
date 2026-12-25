using Ashkan.Office.Api.Data;
using Ashkan.Office.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace Ashkan.Office.Api;
public static class SeedData {
    public static async Task InitializeAsync(IServiceProvider sp) {
        var db = sp.GetRequiredService<OfficeDbContext>();
        var roles = sp.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var users = sp.GetRequiredService<UserManager<AppUser>>();
        foreach (var role in new[] { "Admin", "Manager", "Employee" })
            if (!await roles.RoleExistsAsync(role)) await roles.CreateAsync(new IdentityRole<Guid>(role));
        var rolePermissions = new Dictionary<string, string[]> {
            ["Admin"] = ["Reports.Read", "Users.Manage", "Departments.Manage", "Letters.Manage", "Tasks.Manage"],
            ["Manager"] = ["Reports.Read", "Letters.Manage", "Tasks.Manage"],
            ["Employee"] = []
        };
        foreach (var (roleName, permissions) in rolePermissions) {
            var role = await roles.FindByNameAsync(roleName);
            if (role is null) continue;
            var existing = await roles.GetClaimsAsync(role);
            foreach (var permission in permissions.Where(x => !existing.Any(c => c.Type == "permission" && c.Value == x)))
                await roles.AddClaimAsync(role, new System.Security.Claims.Claim("permission", permission));
        }
        if (!await db.Departments.AnyAsync()) {
            db.Departments.AddRange(new Department { Code="CEO", Name="مدیریت عامل" },
                new Department { Code="IT", Name="فناوری اطلاعات" }, new Department { Code="HR", Name="منابع انسانی" },
                new Department { Code="FIN", Name="امور مالی" });
            await db.SaveChangesAsync();
        }
        const string email = "admin@ashkan-office.test";
        if (await users.FindByEmailAsync(email) is null) {
            var admin = new AppUser { UserName=email, Email=email, EmailConfirmed=true, DisplayName="اشکان احمدی", PersonnelCode="10001" };
            var result = await users.CreateAsync(admin, "Admin1234!");
            if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(x => x.Description)));
            await users.AddToRoleAsync(admin, "Admin");
        }
    }
}
