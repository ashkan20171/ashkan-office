using Ashkan.Office.Api.Contracts;
using Ashkan.Office.Api.Data;
using Ashkan.Office.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace Ashkan.Office.Api.Controllers;
[ApiController, Authorize, Route("api/departments")]
public sealed class DepartmentsController(OfficeDbContext db) : ControllerBase {
    [HttpGet] public async Task<IActionResult> GetAll() {
        var query = db.Departments.AsNoTracking();
        if (!User.IsInRole("Admin") && !User.IsInRole("Manager")) {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userId, out var id)) return Unauthorized();
            var departmentId = await db.Users.Where(u => u.Id == id).Select(u => u.DepartmentId).FirstOrDefaultAsync();
            if (departmentId is null) return Ok(Array.Empty<object>());
            query = query.Where(d => d.Id == departmentId);
        }
        return Ok(await query.OrderBy(x=>x.Code)
            .Select(x=>new {x.Id,x.Code,x.Name,x.ParentId,UserCount=db.Users.Count(u=>u.DepartmentId==x.Id)}).ToListAsync());
    }
    [HttpPut("{id:guid}"), Authorize(Policy="Departments.Manage")]
    public async Task<IActionResult> Update(Guid id, CreateDepartmentRequest r) {
        var d=await db.Departments.FindAsync(id);if(d is null)return NotFound();
        if(await db.Departments.AnyAsync(x=>x.Id!=id&&x.Code==r.Code.Trim()))return Conflict(new{message="کد واحد تکراری است."});
        if (r.ParentId == id) return BadRequest(new { message = "یک واحد نمی‌تواند والد خودش باشد." });
        if (r.ParentId is not null && !await db.Departments.AnyAsync(x => x.Id == r.ParentId))
            return BadRequest(new { message = "واحد والد یافت نشد." });
        if (r.ParentId is not null && await WouldCreateCycle(id, r.ParentId.Value))
            return BadRequest(new { message = "انتخاب این والد باعث ایجاد چرخه در ساختار سازمانی می‌شود." });
        d.Code=r.Code.Trim();d.Name=r.Name.Trim();d.ParentId=r.ParentId;await db.SaveChangesAsync();return NoContent();
    }
    [HttpDelete("{id:guid}"), Authorize(Policy="Departments.Manage")]
    public async Task<IActionResult> Delete(Guid id) {
        var d=await db.Departments.FindAsync(id);if(d is null)return NotFound();
        if(await db.Users.AnyAsync(x=>x.DepartmentId==id)||await db.Departments.AnyAsync(x=>x.ParentId==id))return Conflict(new{message="ابتدا اعضا و واحدهای زیرمجموعه را منتقل کنید."});
        db.Departments.Remove(d);await db.SaveChangesAsync();return NoContent();
    }
    [HttpPost, Authorize(Policy="Departments.Manage")]
    public async Task<IActionResult> Create(CreateDepartmentRequest r) {
        if(await db.Departments.AnyAsync(x=>x.Code==r.Code))return Conflict(new{message="کد واحد تکراری است."});
        if(r.ParentId is not null && !await db.Departments.AnyAsync(x=>x.Id==r.ParentId))return BadRequest(new{message="واحد والد یافت نشد."});
        var d=new Department{Code=r.Code.Trim(),Name=r.Name.Trim(),ParentId=r.ParentId};db.Departments.Add(d);await db.SaveChangesAsync();
        return Ok(new{x=d.Id,d.Code,d.Name,d.ParentId});
    }

    [HttpGet("tree")]
    public async Task<IActionResult> GetTree()
    {
        var rows = await db.Departments.AsNoTracking().OrderBy(x => x.Code)
            .Select(x => new { x.Id, x.Code, x.Name, x.ParentId,
                UserCount = db.Users.Count(u => u.DepartmentId == x.Id) }).ToListAsync();
        if (!User.IsInRole("Admin") && !User.IsInRole("Manager"))
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userId, out var id)) return Unauthorized();
            var own = rows.FirstOrDefault(x => db.Users.Any(u => u.Id == id && u.DepartmentId == x.Id));
            if (own is null) return Ok(Array.Empty<object>());
            rows = rows.Where(x => x.Id == own.Id).ToList();
        }
        var lookup = rows.ToDictionary(x => x.Id, x => new DepartmentTreeNode(x.Id, x.Code, x.Name, x.ParentId, x.UserCount, new List<DepartmentTreeNode>()));
        var roots = new List<DepartmentTreeNode>();
        foreach (var row in rows)
        {
            var node = lookup[row.Id];
            if (row.ParentId is Guid parentId && lookup.TryGetValue(parentId, out var parent)) parent.Children.Add(node);
            else roots.Add(node);
        }
        return Ok(roots);
    }

    private async Task<bool> WouldCreateCycle(Guid departmentId, Guid proposedParentId)
    {
        var parentById = await db.Departments.AsNoTracking().Select(x => new { x.Id, x.ParentId }).ToDictionaryAsync(x => x.Id, x => x.ParentId);
        var visited = new HashSet<Guid>();
        var current = proposedParentId;
        while (visited.Add(current))
        {
            if (current == departmentId) return true;
            if (!parentById.TryGetValue(current, out var parent) || parent is null) return false;
            current = parent.Value;
        }
        return true;
    }

    private sealed record DepartmentTreeNode(Guid Id, string Code, string Name, Guid? ParentId, int UserCount, List<DepartmentTreeNode> Children);
}
