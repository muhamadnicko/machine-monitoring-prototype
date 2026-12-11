using MachineMonitoring.Agent.Config;
using MachineMonitoring.Agent.Services;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<Worker>();

builder.Services.Configure<CadenceSettings>(
    builder.Configuration.GetSection(CadenceSettings.SectionName));

builder.Services.Configure<KafkaSettings>(
    builder.Configuration.GetSection(KafkaSettings.SectionName));

var host = builder.Build();
host.Run();