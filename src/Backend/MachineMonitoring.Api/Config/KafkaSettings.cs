namespace MachineMonitoring.Api.Config;

public class KafkaSettings
{
    public const string SectionName = "KafkaSettings";

    public string BootstrapServers { get; set; } = "localhost:9092";
    public string TopicName { get; set; } = "machine-telemetry";
    public string GroupId { get; set; } = "telemetry-ingestion-group";
    public string SecurityProtocol { get; set; } = "SaslPlaintext";
    public string SaslMechanism { get; set; } = "Plain";
    public string SaslUsername { get; set; } = "agent-user";
    public string SaslPassword { get; set; } = "agent-secret-key";
}