using Confluent.Kafka;
using Confluent.Kafka.Admin;
using MachineMonitoring.Api.Config;
using MachineMonitoring.Api.Data;
using MachineMonitoring.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace MachineMonitoring.Api.Services;

public class TelemetryIngestionService : BackgroundService
{
    private readonly ILogger<TelemetryIngestionService> _logger;
    private readonly IDbContextFactory<AppDbContext> _dbContextFactory;
    private readonly ConsumerConfig _consumerConfig;
    private readonly KafkaSettings _kafkaSettings;

    public TelemetryIngestionService(
        ILogger<TelemetryIngestionService> logger,
        IDbContextFactory<AppDbContext> dbContextFactory,
        IOptions<KafkaSettings> kafkaOptions)
    {
        _logger = logger;
        _dbContextFactory = dbContextFactory;
        _kafkaSettings = kafkaOptions.Value;

        Enum.TryParse(_kafkaSettings.SecurityProtocol, true, out SecurityProtocol securityProtocol);
        Enum.TryParse(_kafkaSettings.SaslMechanism, true, out SaslMechanism saslMechanism);

        _consumerConfig = new ConsumerConfig
        {
            BootstrapServers = _kafkaSettings.BootstrapServers,
            GroupId = _kafkaSettings.GroupId,
            SecurityProtocol = securityProtocol,
            SaslMechanism = saslMechanism,
            SaslUsername = _kafkaSettings.SaslUsername,
            SaslPassword = _kafkaSettings.SaslPassword,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        };
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();

        // 1. Ensure Kafka topic exists before subscribing
        await EnsureTopicExistsAsync();

        using var consumer = new ConsumerBuilder<string, string>(_consumerConfig).Build();
        consumer.Subscribe(_kafkaSettings.TopicName);

        _logger.LogInformation("Kafka Ingestion Worker started, listening to topic: {Topic}", _kafkaSettings.TopicName);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var consumeResult = consumer.Consume(TimeSpan.FromMilliseconds(500));
                if (consumeResult == null) continue;

                var payload = JsonSerializer.Deserialize<MachineTelemetryPayload>(
                    consumeResult.Message.Value,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                );

                if (payload != null)
                {
                    bool persisted = false;
                    int retryCount = 0;

                    while (!persisted && !stoppingToken.IsCancellationRequested)
                    {
                        try
                        {
                            await PersistTelemetryAsync(payload, stoppingToken);
                            persisted = true;
                        }
                        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                        {
                            retryCount++;
                            var delayMs = Math.Min(1000 * (int)Math.Pow(2, retryCount), 15000); //max 15 second

                            _logger.LogError(ex, 
                                "Database write failed for Machine {MachineId}. Retrying in {Delay}ms (Attempt {Attempt})...", 
                                payload.AgentId, delayMs, retryCount);

                            await Task.Delay(delayMs, stoppingToken);
                        }
                    }

                    if (persisted)
                    {
                        consumer.Commit(consumeResult);
                    }
                }
            }
            catch (ConsumeException ex) when (ex.Error.Code == ErrorCode.UnknownTopicOrPart)
            {
                _logger.LogWarning("Topic '{Topic}' not available yet on broker. Retrying in 3 seconds...", _kafkaSettings.TopicName);
                await Task.Delay(3000, stoppingToken);
            }
            catch (ConsumeException ex)
            {
                _logger.LogError(ex, "Kafka Consume Error: {Reason}", ex.Error.Reason);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing incoming telemetry payload.");
            }
        }

        consumer.Close();
    }

    private async Task EnsureTopicExistsAsync()
    {
        var adminConfig = new AdminClientConfig
        {
            BootstrapServers = _consumerConfig.BootstrapServers,
            SecurityProtocol = _consumerConfig.SecurityProtocol,
            SaslMechanism = _consumerConfig.SaslMechanism,
            SaslUsername = _consumerConfig.SaslUsername,
            SaslPassword = _consumerConfig.SaslPassword
        };

        using var adminClient = new AdminClientBuilder(adminConfig).Build();
        try
        {
            await adminClient.CreateTopicsAsync(new[]
            {
                new TopicSpecification
                {
                    Name = _kafkaSettings.TopicName,
                    ReplicationFactor = 1,
                    NumPartitions = 1
                }
            });
            _logger.LogInformation("Kafka topic '{Topic}' verified / created successfully.", _kafkaSettings.TopicName);
        }
        catch (CreateTopicsException ex) when (ex.Results[0].Error.Code == ErrorCode.TopicAlreadyExists)
        {
            // Topic already exists
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not verify topic creation via AdminClient.");
        }
    }

    private async Task PersistTelemetryAsync(MachineTelemetryPayload payload, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var machine = await dbContext.Machines.FirstOrDefaultAsync(m => m.MachineId == payload.AgentId, cancellationToken);
        if (machine == null)
        {
            machine = new Machine
            {
                MachineId = payload.AgentId,
                Hostname = payload.Hostname,
                LastSeen = payload.Timestamp,
                IsOnline = true,
                LatestCpuPct = payload.CpuUsagePercent,
                LatestMemPct = payload.MemoryUsagePercent
            };
            dbContext.Machines.Add(machine);
        }
        else
        {
            if (payload.Timestamp > machine.LastSeen)
            {
                machine.Hostname = payload.Hostname;
                machine.LastSeen = payload.Timestamp;
                machine.IsOnline = true;
                machine.LatestCpuPct = payload.CpuUsagePercent;
                machine.LatestMemPct = payload.MemoryUsagePercent;
            }
        }

        dbContext.MetricsHistory.Add(new MetricsHistory
        {
            MachineId = payload.AgentId,
            Timestamp = payload.Timestamp,
            CpuUsagePercent = payload.CpuUsagePercent,
            MemoryUsagePercent = payload.MemoryUsagePercent
        });
        
        if (payload.Drives != null && payload.Drives.Count() > 0)
        {
            foreach (var drive in payload.Drives)
            {
                dbContext.DriveHistory.Add(new DriveHistory
                {
                    MachineId = payload.AgentId,
                    Timestamp = payload.Timestamp,
                    DriveName = drive.DriveName,
                    TotalBytes = drive.TotalCapacityBytes,
                    FreeBytes = drive.FreeBytes,
                    UsedBytes = drive.UsedBytes
                });
            }
        }
        
        if (payload.Projects != null && payload.Projects.Count() > 0)
        {
           foreach (var project in payload.Projects)
            {
                dbContext.ProjectHistory.Add(new ProjectHistory
                {
                    MachineId = payload.AgentId,
                    Timestamp = payload.Timestamp,
                    ProjectName = project.ProjectName,
                    SizeBytes = project.SizeBytes
                });
            } 
        }
        

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}