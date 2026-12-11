using System;
using System.Collections.Generic;

namespace MachineMonitoring.Agent.Models;

public record DriveTelemetry(
    string DriveName,
    long TotalCapacityBytes,
    long FreeBytes,
    long UsedBytes
);

public record ProjectTelemetry(
    string ProjectName,
    long SizeBytes
);

public record MachineTelemetryPayload(
    Guid MessageId,
    string AgentId,
    string Hostname,
    DateTime Timestamp,
    double CpuUsagePercent,
    double MemoryUsagePercent,
    List<DriveTelemetry> Drives,
    List<ProjectTelemetry> Projects
);

public class OutboxMessage
{
    public long Id { get; set; }
    public string PayloadJson { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}