using MachineMonitoring.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MachineMonitoring.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class ProjectsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ProjectsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetProjectStorageAggregations()
    {
        // Get the latest project storage snapshot per project per machine
        var latestProjectSnapshots = await _db.ProjectHistory
            .GroupBy(p => new { p.ProjectName, p.MachineId })
            .Select(g => g.OrderByDescending(x => x.Timestamp).First())
            .ToListAsync();

        var result = latestProjectSnapshots
            .GroupBy(p => p.ProjectName)
            .Select(g => new
            {
                ProjectName = g.Key,
                TotalSizeBytes = g.Sum(x => x.SizeBytes),
                MachineBreakdown = g.Select(x => new
                {
                    x.MachineId,
                    x.SizeBytes,
                    x.Timestamp
                }).ToList()
            })
            .OrderByDescending(p => p.TotalSizeBytes)
            .ToList();

        return Ok(result);
    }

    [HttpGet("{machineId}")]
    public async Task<IActionResult> GetProjectsByMachine(string machineId)
    {
        var latestTimestamp = await _db.ProjectHistory
            .Where(p => p.MachineId == machineId)
            .MaxAsync(p => (DateTime?)p.Timestamp);

        if (!latestTimestamp.HasValue)
        {
            return Ok(new List<object>());
        }

        var projects = await _db.ProjectHistory
            .Where(p => p.MachineId == machineId && p.Timestamp == latestTimestamp.Value)
            .Select(p => new
            {
                p.ProjectName,
                SizeBytes = p.SizeBytes,
                p.Timestamp
            })
            .OrderByDescending(p => p.SizeBytes)
            .ToListAsync();

        return Ok(projects);
    }
}