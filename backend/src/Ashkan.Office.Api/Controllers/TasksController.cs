using System.Security.Claims;
using Ashkan.Office.Api.Contracts;
using Ashkan.Office.Api.Data;
using Ashkan.Office.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace Ashkan.Office.Api.Controllers;
[ApiController, Authorize, Route("api/tasks")]
public sealed class TasksController(OfficeDbContext db) : ControllerBase {
    [HttpGet] public async Task<IActionResult> GetAll([FromQuery]TaskState? status,[FromQuery]bool mine=false){
        var q=db.Tasks.AsNoTracking().Include(x=>x.AssignedTo).AsQueryable();if(status.HasValue)q=q.Where(x=>x.Status==status);
        if(!User.IsInRole("Admin")&&!User.IsInRole("Manager")&&Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var uid))q=q.Where(x=>x.AssignedToId==uid||x.CreatedById==uid);
        else if(mine&&Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var mineId))q=q.Where(x=>x.AssignedToId==mineId);
        return Ok((await q.OrderBy(x=>x.DueAtUtc).ToListAsync()).Select(Map));
    }
    [HttpPost, Authorize(Policy="Tasks.Manage")] public async Task<IActionResult> Create(CreateTaskRequest r){
        if(!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var uid))return Unauthorized();
        if(r.AssignedToId is not null) {
            var target = await db.Users.Where(x => x.Id == r.AssignedToId && x.IsActive).Select(x => new { x.Id, x.DepartmentId }).FirstOrDefaultAsync();
            if (target is null) return BadRequest(new { message = "کاربر مقصد یافت نشد یا غیرفعال است." });
            if (!User.IsInRole("Admin") && !User.IsInRole("Manager")) {
                var actorDepartments = await db.UserDepartmentMemberships.Where(m => m.UserId == uid).Select(m => m.DepartmentId).ToListAsync();
                var primaryDepartment = await db.Users.Where(x => x.Id == uid).Select(x => x.DepartmentId).FirstOrDefaultAsync();
                if (primaryDepartment is Guid primary) actorDepartments.Add(primary);
                var targetIsMember = target.DepartmentId is Guid targetDepartment && actorDepartments.Contains(targetDepartment)
                    || await db.UserDepartmentMemberships.AnyAsync(m => m.UserId == target.Id && actorDepartments.Contains(m.DepartmentId));
                if (!targetIsMember) return Forbid();
            }
        }
        var x=new OfficeTask{Title=r.Title.Trim(),Description=r.Description,Priority=r.Priority,AssignedToId=r.AssignedToId,CreatedById=uid,DueAtUtc=r.DueAtUtc};
        db.Tasks.Add(x);
        if (x.AssignedToId is Guid assignee && assignee != uid)
            NotificationsController.Add(db, assignee, "وظیفه جدید به شما محول شد", $"وظیفه «{x.Title}» برای شما ثبت شده است.", "Task", x.Id.ToString());
        await db.SaveChangesAsync();await db.Entry(x).Reference(a=>a.AssignedTo).LoadAsync();return Created($"/api/tasks/{x.Id}",Map(x));
    }
    [HttpPatch("{id:guid}")] public async Task<IActionResult> Update(Guid id,UpdateTaskRequest r){
        if(r.Progress is <0 or >100)return BadRequest(new{message="درصد پیشرفت باید بین ۰ تا ۱۰۰ باشد."});
        var x=await db.Tasks.Include(t=>t.AssignedTo).FirstOrDefaultAsync(t=>t.Id==id);if(x is null)return NotFound();
        var uid=User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin=User.IsInRole("Admin")||User.IsInRole("Manager");
        if(!isAdmin && (!Guid.TryParse(uid,out var actorId) || (x.AssignedToId!=actorId && x.CreatedById!=actorId)))return Forbid();
        x.Status=r.Status;x.Progress=r.Status==TaskState.Done?100:r.Progress;await db.SaveChangesAsync();return NoContent();
    }
    [HttpDelete("{id:guid}"), Authorize(Policy="Tasks.Manage")] public async Task<IActionResult> Delete(Guid id){
        var x=await db.Tasks.FindAsync(id);if(x is null)return NotFound();
        var uid=User.FindFirstValue(ClaimTypes.NameIdentifier);var isAdmin=User.IsInRole("Admin")||User.IsInRole("Manager");
        if(!isAdmin && (!Guid.TryParse(uid,out var actorId)||x.CreatedById!=actorId))return Forbid();
        db.Tasks.Remove(x);await db.SaveChangesAsync();return NoContent();
    }
    private static TaskDto Map(OfficeTask x)=>new(x.Id,x.Title,x.Description,x.Status,x.Progress,x.Priority,x.AssignedTo?.DisplayName,x.DueAtUtc,x.CreatedAtUtc);
}
