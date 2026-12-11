using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Management;
using MachineMonitoring.Agent.Models;

namespace MachineMonitoring.Agent.Services;

public class SystemMetricCollector
{
    private readonly PerformanceCounter? _cpuCounter;
    private readonly PerformanceCounter? _ramCounter;
    private static string? _cachedMachineId;

    public SystemMetricCollector()
    {
        if (OperatingSystem.IsWindows())
        {
            try
            {
                _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
                _cpuCounter.NextValue(); // First sample in PerformanceCounter is always 0

                _ramCounter = new PerformanceCounter("Memory", "Available MBytes");
            }
            catch
            {
                // Fallback if performance counters are unavailable
            }
        }
    }

    /// <summary>
    /// Gets a unique hardware-bound ID for the current Windows host.
    /// Priority: SMBIOS UUID -> Windows MachineGUID -> Environment.MachineName
    /// </summary>
    public string GetUniqueMachineId()
    {
        if (!string.IsNullOrEmpty(_cachedMachineId))
        {
            return _cachedMachineId;
        }

        // 1. Attempt to query SMBIOS UUID via WMI
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT UUID FROM Win32_ComputerSystemProduct");
            foreach (ManagementObject obj in searcher.Get().Cast<ManagementObject>())
            {
                string? uuid = obj["UUID"]?.ToString()?.Trim();
                if (!string.IsNullOrEmpty(uuid) && !uuid.Equals("FFFFFFFF-FFFF-FFFF-FFFF-FFFFFFFFFFFF", StringComparison.OrdinalIgnoreCase))
                {
                    _cachedMachineId = uuid;
                    return _cachedMachineId;
                }
            }
        }
        catch
        {
            // Fallback if WMI query fails or is restricted by permissions
        }

        // 2. Fallback: Query Windows MachineGuid from Registry
        try
        {
            using var key = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)
                                       .OpenSubKey(@"SOFTWARE\Microsoft\Cryptography");
            string? machineGuid = key?.GetValue("MachineGuid")?.ToString();
            if (!string.IsNullOrEmpty(machineGuid))
            {
                _cachedMachineId = machineGuid;
                return _cachedMachineId;
            }
        }
        catch
        {
            // Fallback if Registry access is blocked
        }

        // 3. Last-resort fallback: Hostname
        _cachedMachineId = Environment.MachineName;
        return _cachedMachineId;
    }

    public double GetCpuUsage()
    {
        if (OperatingSystem.IsWindows() && _cpuCounter != null)
        {
            try
            {
                return Math.Round(_cpuCounter.NextValue(), 2);
            }
            catch
            {
                // Ignore transient counter read exceptions
            }
        }

        return 0.0;
    }

    public double GetMemoryUsage()
    {
        if (OperatingSystem.IsWindows())
        {
            // 1. Primary: Use Win32 API to match Windows Task Manager system memory load
            var memStatus = new MEMORYSTATUSEX();
            if (GlobalMemoryStatusEx(ref memStatus))
            {
                return Math.Round((double)memStatus.dwMemoryLoad, 2);
            }

            // 2. Fallback: PerformanceCounter Available MBytes vs Total Physical RAM
            if (_ramCounter != null)
            {
                try
                {
                    float availableMb = _ramCounter.NextValue();
                    var gcInfo = GC.GetGCMemoryInfo();
                    double totalMb = (double)gcInfo.TotalAvailableMemoryBytes / (1024 * 1024);

                    if (totalMb > 0)
                    {
                        double usedMb = totalMb - availableMb;
                        return Math.Round((usedMb / totalMb) * 100, 2);
                    }
                }
                catch
                {
                    // Fallback
                }
            }
        }

        return 0.0;
    }

    public List<DriveTelemetry> GetDrives()
    {
        var drives = new List<DriveTelemetry>();
        foreach (var drive in DriveInfo.GetDrives())
        {
            if (!drive.IsReady) continue;

            drives.Add(new DriveTelemetry(
                DriveName: drive.Name,
                TotalCapacityBytes: drive.TotalSize,
                FreeBytes: drive.AvailableFreeSpace,
                UsedBytes: drive.TotalSize - drive.AvailableFreeSpace
            ));
        }

        return drives;
    }

    public List<ProjectTelemetry> GetProjectFolderSizes(IEnumerable<string> targetDirectories)
    {
        var projects = new List<ProjectTelemetry>();

        foreach (var targetDirectory in targetDirectories)
        {
            if (!Directory.Exists(targetDirectory)) continue;

            foreach (var dir in Directory.GetDirectories(targetDirectory))
            {
                var dirInfo = new DirectoryInfo(dir);
                long size = CalculateDirectorySize(dirInfo);
                projects.Add(new ProjectTelemetry(dirInfo.Name, size));
            }
        }

        return projects
        .GroupBy(p => p.ProjectName)
        .Select(g => g.First())
        .ToList();
    }

    private static long CalculateDirectorySize(DirectoryInfo dirInfo)
    {
        long size = 0;
        try
        {
            var enumOptions = new System.IO.EnumerationOptions
            {
                IgnoreInaccessible = true,
                RecurseSubdirectories = true
            };

            foreach (var file in dirInfo.EnumerateFiles("*", enumOptions))
            {
                size += file.Length;
            }
        }
        catch (Exception)
        {
            
        }

        return size;
    }

    #region Win32 Memory Native Structs & Imports
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad; // Total system RAM usage percentage (0 - 100)
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;

        public MEMORYSTATUSEX()
        {
            dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);
    #endregion
}