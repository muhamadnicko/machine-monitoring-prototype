using MachineMonitoring.Api.Config;
using MachineMonitoring.Api.Data;
using MachineMonitoring.Api.Services;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found in configuration.");

// Registers BOTH IDbContextFactory<AppDbContext> and scoped AppDbContext cleanly
builder.Services.AddDbContextFactory<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.Configure<KafkaSettings>(
    builder.Configuration.GetSection(KafkaSettings.SectionName));

// Add Hosted Ingestion Worker
builder.Services.AddHostedService<TelemetryIngestionService>();

// CORS Setup for React Portal
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Configure Controllers with Custom UTC DateTime JSON Converter
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Create an explicit IServiceScope to safely run EnsureCreated at startup
using (var scope = app.Services.CreateScope())
{
    var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<AppDbContext>>();
    using var db = dbFactory.CreateDbContext();
    db.Database.EnsureCreated();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowReactApp");
app.UseAuthorization();
app.MapControllers();

app.Run();

/// <summary>
/// Custom JSON converter that explicitly appends the ISO 8601 'Z' suffix to all 
/// outgoing DateTime properties, signaling UTC to client applications.
/// </summary>
public class UtcDateTimeJsonConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var dateString = reader.GetString();
        return string.IsNullOrEmpty(dateString)
            ? default
            : DateTime.Parse(dateString, null, System.Globalization.DateTimeStyles.AdjustToUniversal);
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        // Force ISO 8601 UTC representation (e.g., "2026-10-19T16:28:55.7912129Z")
        var utcDateTime = DateTime.SpecifyKind(value, DateTimeKind.Utc);
        writer.WriteStringValue(utcDateTime.ToString("o"));
    }
}