
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MachineMonitoring.Api.Models;

public class Machine
{
    [Key]
    [MaxLength(64)]
    public string MachineId { get; set; } = string.Empty;

    [Required]
    [MaxLength(128)]
    public string Hostname { get; set; } = string.Empty;

    public DateTime LastSeen { get; set; }
    public bool IsOnline { get; set; } = true;
    public double LatestCpuPct { get; set; }
    public double LatestMemPct { get; set; }

    public ICollection<MetricsHistory> Metrics { get; set; } = new List<MetricsHistory>();
    public ICollection<DriveHistory> Drives { get; set; } = new List<DriveHistory>();
    public ICollection<ProjectHistory> Projects { get; set; } = new List<ProjectHistory>();
}

public class MetricsHistory
{
    [Key]
    public long Id { get; set; }

    [Required]
    [MaxLength(64)]
    public string MachineId { get; set; } = string.Empty;

    [ForeignKey(nameof(MachineId))]
    public Machine? Machine { get; set; }

    public DateTime Timestamp { get; set; }
    public double CpuUsagePercent { get; set; }
    public double MemoryUsagePercent { get; set; }
}

public class DriveHistory
{
    [Key]
    public long Id { get; set; }

    [Required]
    [MaxLength(64)]
    public string MachineId { get; set; } = string.Empty;

    [ForeignKey(nameof(MachineId))]
    public Machine? Machine { get; set; }

    public DateTime Timestamp { get; set; }

    [Required]
    [MaxLength(16)]
    public string DriveName { get; set; } = string.Empty;

    public long TotalBytes { get; set; }
    public long FreeBytes { get; set; }
    public long UsedBytes { get; set; }
}

public class ProjectHistory
{
    [Key]
    public long Id { get; set; }

    [Required]
    [MaxLength(64)]
    public string MachineId { get; set; } = string.Empty;

    [ForeignKey(nameof(MachineId))]
    public Machine? Machine { get; set; }

    public DateTime Timestamp { get; set; }

    [Required]
    [MaxLength(128)]
    public string ProjectName { get; set; } = string.Empty;

    public long SizeBytes { get; set; }
}