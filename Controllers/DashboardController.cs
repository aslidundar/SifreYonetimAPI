using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SifreYonetimAPI.Data;

namespace SifreYonetimAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SuperAdmin")]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _context;

    public DashboardController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetDashboard()
    {
        var today = DateTime.Today;

        var result = new
        {
            TotalCompanies = await _context.Companies.CountAsync(c => c.IsActive),

            TotalUsers = await _context.Users.CountAsync(u => u.IsActive),

            TotalDevices = await _context.Devices.CountAsync(d => d.IsActive),

            TotalCredentials = await _context.Credentials.CountAsync(c => c.IsActive),

            TodayLogs = await _context.AccessLogs
                .CountAsync(a => a.ActionAt >= today),

            LastLogs = await _context.AccessLogs
                .Include(a => a.User)
                .OrderByDescending(a => a.ActionAt)
                .Take(10)
                .Select(a => new
                {
                    User = a.User != null ? a.User.FullName : "Sistem",
                    a.ActionType,
                    a.EntityType,
                    a.Reason,
                    a.ActionAt
                })
                .ToListAsync()
        };

        return Ok(result);
    }
}