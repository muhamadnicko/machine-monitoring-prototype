namespace MachineMonitoring.Agent.Config;

public class KafkaSettings
{
    public const string SectionName = "KafkaSettings";

    public string BootstrapServers { get; set; } = "localhost:9092";
    public string TopicName { get; set; } = "machine-telemetry";
    public string SecurityProtocol { get; set; } = "SaslPlaintext";
    public string SaslMechanism { get; set; } = "Plain";
    public string SaslUsername { get; set; } = "agent-user";
    public string SaslPassword { get; set; } = "agent-secret-key";
    public int MessageTimeoutMs { get; set; } = 3000;
}