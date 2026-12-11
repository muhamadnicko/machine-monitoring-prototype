namespace MachineMonitoring.Api.Models;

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
    string AgentId,
    string Hostname,
    DateTime Timestamp,
    double CpuUsagePercent,
    double MemoryUsagePercent,
    List<DriveTelemetry> Drives,
    List<ProjectTelemetry> Projects
);