using Ashkan.Office.Api.Data;
using Ashkan.Office.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace Ashkan.Office.Api.Controllers;
[ApiController,Authorize,Route("api/dashboard")]
public sealed class DashboardController(OfficeDbContext db):ControllerBase{
    [HttpGet("summary")] public async Task<IActionResult> Summary(){
        var today=DateTime.UtcNow.Date;
        return Ok(new{letters=await db.Letters.CountAsync(),pendingLetters=await db.Letters.CountAsync(x=>x.Status==LetterStatus.InReview||x.Status==LetterStatus.Referred),
            activeTasks=await db.Tasks.CountAsync(x=>x.Status!=TaskState.Done),overdueTasks=await db.Tasks.CountAsync(x=>x.Status!=TaskState.Done&&x.DueAtUtc<today),
            activeUsers=await db.Users.CountAsync(x=>x.IsActive),departments=await db.Departments.CountAsync(),
            recentLetters=await db.Letters.AsNoTracking().OrderByDescending(x=>x.CreatedAtUtc).Take(6).Select(x=>new{x.Id,x.Number,x.Subject,x.Type,x.Status,x.Priority,x.CreatedAtUtc}).ToListAsync()});
    }
}
