namespace MachineMonitoring.Agent.Config;

public class CadenceSettings
{
    public const string SectionName = "CadenceSettings";

    public int CpuMemoryIntervalSeconds { get; set; } = 10;
    public int LogicalDrivesIntervalMinutes { get; set; } = 5;
    public int ProjectFoldersIntervalMinutes { get; set; } = 30;

    public string[] TargetScanDirectories { get; set; } =
    {
        @"C:\Projects"
    };
}