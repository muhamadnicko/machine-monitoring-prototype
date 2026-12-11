using System.Text.Json;
using Confluent.Kafka;
using MachineMonitoring.Agent.Config;
using MachineMonitoring.Agent.Models;
using MachineMonitoring.Agent.Storage;
using Microsoft.Extensions.Options;

namespace MachineMonitoring.Agent.Services;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly SystemMetricCollector _collector;
    private readonly OutboxStore _outbox;
    private readonly ProducerConfig _kafkaConfig;
    private readonly CadenceSettings _cadence;
    private readonly KafkaSettings _kafkaSettings;

    // Thread-safe in-memory cache for slower cadence metrics
    private List<DriveTelemetry>? _pendingDrives = new();
    private List<ProjectTelemetry>? _pendingProjects = new();
    private readonly object _driveLock = new();
    private readonly object _projectLock = new();

    public Worker(
        ILogger<Worker> logger,
        IOptions<CadenceSettings> cadenceOptions,
        IOptions<KafkaSettings> kafkaOptions)
    {
        _logger = logger;
        _collector = new SystemMetricCollector();
        _outbox = new OutboxStore();
        _cadence = cadenceOptions.Value;
        _kafkaSettings = kafkaOptions.Value;

        // Parse SecurityProtocol & SaslMechanism enums dynamically from configuration
        Enum.TryParse(_kafkaSettings.SecurityProtocol, true, out SecurityProtocol securityProtocol);
        Enum.TryParse(_kafkaSettings.SaslMechanism, true, out SaslMechanism saslMechanism);

        _kafkaConfig = new ProducerConfig
        {
            BootstrapServers = _kafkaSettings.BootstrapServers,
            SecurityProtocol = securityProtocol,
            SaslMechanism = saslMechanism,
            SaslUsername = _kafkaSettings.SaslUsername,
            SaslPassword = _kafkaSettings.SaslPassword,
            MessageTimeoutMs = _kafkaSettings.MessageTimeoutMs
        };
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var producer = new ProducerBuilder<string, string>(_kafkaConfig).Build();
        string uniqueMachineId = _collector.GetUniqueMachineId();

        _logger.LogInformation(
            "Agent Worker initialized. Agent ID: {AgentId}. Broker: {Broker}. Cadences -> CPU/Mem: {CpuSec}s, Drives: {DriveMin}m, Projects: {ProjMin}m. Target Scan Directories: {DirsCount}",
            uniqueMachineId,
            _kafkaSettings.BootstrapServers,
            _cadence.CpuMemoryIntervalSeconds,
            _cadence.LogicalDrivesIntervalMinutes,
            _cadence.ProjectFoldersIntervalMinutes,
            _cadence.TargetScanDirectories?.Length ?? 0);

        // 1. Launch background tasks for drive & project scanning
        _ = RunLogicalDrivesLoopAsync(stoppingToken);
        _ = RunProjectFoldersLoopAsync(stoppingToken);

        // 2. Primary fast loop: Collect CPU/Memory and publish combined payload to Kafka
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(_cadence.CpuMemoryIntervalSeconds));

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                // Retrieve thread-safe snapshots of cached drive and project metrics
                List<DriveTelemetry> driveSnapshot = new();
                lock (_driveLock)
                {
                    if (_pendingDrives != null)
                    {
                        driveSnapshot = _pendingDrives;
                        _pendingDrives = null;
                    }
                }

                List<ProjectTelemetry> projectSnapshot = new();
                lock (_projectLock)
                {
                    if (_pendingProjects != null)
                    {
                        projectSnapshot = _pendingProjects;
                        _pendingProjects = null;
                    }
                }

                var payload = new MachineTelemetryPayload(
                    MessageId: Guid.NewGuid(),
                    AgentId: uniqueMachineId,
                    Hostname: Environment.MachineName,
                    Timestamp: DateTime.UtcNow,
                    CpuUsagePercent: _collector.GetCpuUsage(),
                    MemoryUsagePercent: _collector.GetMemoryUsage(),
                    Drives: driveSnapshot,
                    Projects: projectSnapshot
                );

                string jsonPayload = JsonSerializer.Serialize(payload);

                // Publish to Kafka or fallback to local SQLite Outbox
                bool published = await TryPublishToKafkaAsync(producer, payload.AgentId, jsonPayload);

                if (!published)
                {
                    _logger.LogWarning("Kafka broker unreachable. Storing telemetry into local SQLite Outbox...");
                    await _outbox.EnqueueAsync(jsonPayload);
                }
                else
                {
                    await FlushOutboxAsync(producer, uniqueMachineId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled error during primary telemetry loop.");
            }
        }
    }

    private async Task RunLogicalDrivesLoopAsync(CancellationToken stoppingToken)
    {
        UpdateDriveCache();

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(_cadence.LogicalDrivesIntervalMinutes));

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                UpdateDriveCache();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while querying logical drive metrics.");
            }
        }
    }

    private async Task RunProjectFoldersLoopAsync(CancellationToken stoppingToken)
    {
        await UpdateProjectCacheAsync();

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(_cadence.ProjectFoldersIntervalMinutes));

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await UpdateProjectCacheAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while scanning project directory sizes.");
            }
        }
    }

    private void UpdateDriveCache()
    {
        var drives = _collector.GetDrives();
        lock (_driveLock)
        {
            _pendingDrives = drives;
        }
        _logger.LogInformation("Logical drives cache refreshed ({Count} drive(s) detected).", drives.Count);
    }

    private async Task UpdateProjectCacheAsync()
    {
        var directoriesToScan = _cadence.TargetScanDirectories ?? Array.Empty<string>();
        var projects = await Task.Run(() => _collector.GetProjectFolderSizes(directoriesToScan));

        lock (_projectLock)
        {
            _pendingProjects = projects;
        }
        _logger.LogInformation("Project storage cache refreshed ({Count} project folder(s) scanned).", projects.Count);
    }

    private async Task<bool> TryPublishToKafkaAsync(IProducer<string, string> producer, string key, string payloadJson)
    {
        try
        {
            var result = await producer.ProduceAsync(_kafkaSettings.TopicName, new Message<string, string>
            {
                Key = key,
                Value = payloadJson
            });

            _logger.LogInformation("Published to Kafka: Offset [{Offset}] on Partition [{Partition}]",
                result.Offset.Value, result.Partition.Value);

            return result.Status == PersistenceStatus.Persisted;
        }
        catch (KafkaException ex)
        {
            _logger.LogWarning("Kafka Delivery Exception: {Reason}", ex.Error.Reason);
            return false;
        }
    }

    private async Task FlushOutboxAsync(IProducer<string, string> producer, string agentId)
    {
        var pendingMessages = await _outbox.GetPendingAsync(batchSize: 20);
        if (pendingMessages.Count == 0) return;

        _logger.LogInformation("Backfilling {Count} pending message(s) from SQLite Outbox to Kafka...", pendingMessages.Count);

        foreach (var msg in pendingMessages)
        {
            bool success = await TryPublishToKafkaAsync(producer, agentId, msg.PayloadJson);
            if (success)
            {
                await _outbox.DeleteAsync(msg.Id);
            }
            else
            {
                _logger.LogWarning("Flush interrupted: Kafka broker became unreachable during backfill.");
                break;
            }
        }
    }
}