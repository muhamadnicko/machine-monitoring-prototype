using MachineMonitoring.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MachineMonitoring.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class MachinesController : ControllerBase
{
    private readonly AppDbContext _db;

    public MachinesController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllMachines()
    {
        var offlineThreshold = DateTime.UtcNow.AddMinutes(-2);
        
        var latestDriveStats = await _db.DriveHistory
            .GroupBy(d => d.MachineId)
            .Select(g => new
            {
                MachineId = g.Key,
                LatestTimestamp = g.Max(x => x.Timestamp)
            })
            .Join(
                _db.DriveHistory,
                latest => new { latest.MachineId, Timestamp = latest.LatestTimestamp },
                drive => new { drive.MachineId, drive.Timestamp },
                (latest, drive) => drive
            )
            .GroupBy(d => d.MachineId)
            .Select(g => new
            {
                MachineId = g.Key,
                TotalFreeBytes = g.Sum(d => d.FreeBytes),
                TotalCapacityBytes = g.Sum(d => d.TotalBytes)
            })
            .ToDictionaryAsync(x => x.MachineId);

        var machines = await _db.Machines.ToListAsync();

        var result = machines.Select(m =>
        {
            latestDriveStats.TryGetValue(m.MachineId, out var driveStats);

            return new
            {
                m.MachineId,
                m.Hostname,
                m.LastSeen,
                IsOnline = m.LastSeen >= offlineThreshold,
                m.LatestCpuPct,
                m.LatestMemPct,
                TotalFreeDiskBytes = driveStats?.TotalFreeBytes ?? 0,
                TotalDiskCapacityBytes = driveStats?.TotalCapacityBytes ?? 0
            };
        });

        return Ok(result);
    }

    [HttpGet("{machineId}/metrics")]
    public async Task<IActionResult> GetMachineMetrics(string machineId, [FromQuery] string range = "24h")
    {
        var fromTimestamp = range switch
        {
            "1h" => DateTime.UtcNow.AddHours(-1),
            "7h" => DateTime.UtcNow.AddHours(-7),
            _ => DateTime.UtcNow.AddHours(-24)
        };

        var metrics = await _db.MetricsHistory
            .Where(m => m.MachineId == machineId && m.Timestamp >= fromTimestamp)
            .OrderBy(m => m.Timestamp)
            .Select(m => new
            {
                m.Timestamp,
                m.CpuUsagePercent,
                m.MemoryUsagePercent
            })
            .ToListAsync();

        return Ok(metrics);
    }

    [HttpGet("{machineId}/drives")]
    public async Task<IActionResult> GetLatestMachineDrives(string machineId)
    {
        var latestTimestamp = await _db.DriveHistory
            .Where(d => d.MachineId == machineId)
            .MaxAsync(d => (DateTime?)d.Timestamp);

        if (!latestTimestamp.HasValue)
        {
            return Ok(new List<object>());
        }

        var drives = await _db.DriveHistory
            .Where(d => d.MachineId == machineId && d.Timestamp == latestTimestamp.Value)
            .Select(d => new
            {
                d.DriveName,
                d.TotalBytes,
                d.UsedBytes,
                d.FreeBytes,
                d.Timestamp
            })
            .OrderBy(d => d.DriveName)
            .ToListAsync();

        return Ok(drives);
    }
}