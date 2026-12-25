using Ashkan.Office.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace Ashkan.Office.Api.Controllers;
[ApiController,Authorize(Policy="AdminOnly"),Route("api/audit")]
public sealed class AuditController(OfficeDbContext db):ControllerBase{
    [HttpGet] public async Task<IActionResult> Get([FromQuery]int page=1,[FromQuery]int pageSize=50){
        page=Math.Max(1,page);pageSize=Math.Clamp(pageSize,1,200);var q=db.AuditLogs.AsNoTracking().OrderByDescending(x=>x.CreatedAtUtc);
        return Ok(new{total=await q.CountAsync(),page,pageSize,items=await q.Skip((page-1)*pageSize).Take(pageSize).ToListAsync()});
    }
}
