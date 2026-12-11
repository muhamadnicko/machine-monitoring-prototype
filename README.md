# Distributed Machine Monitoring Platform

A distributed machine monitoring prototype built with C#, .NET, Apache Kafka, SQLite, SQL Server, and React.

The project explores an event-driven telemetry pipeline for collecting, processing, storing, and visualizing machine performance data from Windows workstations.

## Dashboard Preview

The dashboard provides an overview of monitored workstations, including
CPU and memory utilization, disk capacity, and project-folder storage usage.

![Machine Monitoring Dashboard](docs/screenshot/dashboard.png)

## **Telemetry flow**

`C# Windows Agent → Apache Kafka → .NET Ingestion API → SQL Server → React Dashboard`

> **Project status:** Functional prototype. The project demonstrates selected telemetry collection, ingestion, persistence, and visualization workflows. It is intended for experimentation and architectural exploration, not as a production-ready monitoring solution.

## Features

- **Windows agent:** Identifies machines using the SMBIOS System UUID and reports the hostname for display.
- **Configurable telemetry collection:** CPU and memory metrics, logical-drive scans, project-folder scans, and target directories can be configured in the Agent's `appsettings.json`.
- **Offline buffering:** A local SQLite outbox using WAL mode buffers telemetry while Kafka is unavailable and publishes pending messages after connectivity is restored.
- **Event-driven ingestion:** The backend consumes JSON telemetry from the `machine-telemetry` Kafka topic and persists the data in SQL Server using Entity Framework Core.
- **REST API:** Provides workstation inventory, CPU and memory history, drive capacity, and project-folder size data.
- **Dashboard:** A React application built with Vite, Tailwind CSS, and Recharts for viewing machine telemetry.

## Technology Stack

- **Agent:** C#, .NET, SQLite
- **Messaging:** Apache Kafka
- **Backend:** ASP.NET Core, Entity Framework Core
- **Database:** Microsoft SQL Server
- **Frontend:** React, Vite, Tailwind CSS, Recharts
- **Local infrastructure:** Docker Compose

## Prerequisites

- .NET SDK compatible with the projects in this repository
- Node.js and npm
- Docker Desktop
- SQL Server (local installation or container)

Check the project files (including target frameworks and package versions) for the exact SDK and runtime versions required.

## Build and Run

Run commands from the repository root unless otherwise specified. The commands and local endpoints below assume the repository's Docker Compose and application configuration are set up for local development.

### 1. Start Kafka and SQL Server

```bash
docker-compose up -d
```

Expected local endpoints, if configured as shown in the Compose file:

- Kafka: `localhost:9092`
- SQL Server: `localhost:1433` (`MachineMonitoringDB`)

Check `docker-compose.yml` for the actual service names, ports, and authentication configuration.

### 2. Configure and start the backend API

From `src/Backend/MachineMonitoring.Api`:

```bash
dotnet run
```

The example local API URL is `http://localhost:5000`. Confirm the actual URL in the application's launch settings or console output.

Configure the database connection and Kafka consumer settings in the backend's local configuration. For example:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=MachineMonitoringDB;User Id=<SQL_USER>;Password=<SQL_PASSWORD>;TrustServerCertificate=True;"
  },
  "KafkaSettings": {
    "BootstrapServers": "localhost:9092",
    "TopicName": "machine-telemetry",
    "GroupId": "telemetry-ingestion-group",
    "SecurityProtocol": "SaslPlaintext",
    "SaslMechanism": "Plain",
    "SaslUsername": "<KAFKA_CONSUMER_USERNAME>",
    "SaslPassword": "<KAFKA_CONSUMER_PASSWORD>"
  }
}
```

Configuration notes:

- `DefaultConnection` is the SQL Server connection string used by Entity Framework Core. Adapt it to the authentication method used by your local SQL Server instance.
- `BootstrapServers` contains the Kafka broker address or addresses.
- `TopicName` must match the topic configured in the agent.
- `GroupId` identifies the Kafka consumer group used by the ingestion service.
- The SASL settings must match the Kafka broker's local authentication configuration.

These are example settings, not working credentials. Supply your own local values using an appropriate development configuration or user secrets. Do not commit real credentials, connection strings, or private endpoints.

### 3. Configure and start the Windows agent

From `src/Agent/MachineMonitoring.Agent`:

```bash
dotnet run
```

Run the agent on a supported Windows workstation. It logs the machine identifier and hostname, connects to Kafka, and begins transmitting telemetry.

Configure collection intervals, scan directories, and Kafka connection settings in the agent's local `appsettings.json`. For example:

```json
{
  "CadenceSettings": {
    "CpuMemoryIntervalSeconds": 10,
    "LogicalDrivesIntervalMinutes": 5,
    "ProjectFoldersIntervalMinutes": 30,
    "TargetScanDirectories": [
      "C:\\Projects"
    ]
  },
  "KafkaSettings": {
    "BootstrapServers": "localhost:9092",
    "TopicName": "machine-telemetry",
    "SecurityProtocol": "SaslPlaintext",
    "SaslMechanism": "Plain",
    "SaslUsername": "<KAFKA_AGENT_USERNAME>",
    "SaslPassword": "<KAFKA_AGENT_PASSWORD>",
    "MessageTimeoutMs": 3000
  }
}
```

Configuration notes:

- `CpuMemoryIntervalSeconds` controls the CPU and memory collection interval, in seconds.
- `LogicalDrivesIntervalMinutes` controls the logical-drive collection interval, in minutes.
- `ProjectFoldersIntervalMinutes` controls how often project folders are scanned, in minutes.
- `TargetScanDirectories` lists the directories included in project-folder scans. Replace the example path with a directory that exists on the target workstation.
- `BootstrapServers` contains the Kafka broker address or addresses.
- `TopicName` is the Kafka topic used by the agent to publish telemetry. It must match the backend's configured topic.
- The SASL settings must match the Kafka broker's local authentication configuration.
- `MessageTimeoutMs` controls the message delivery timeout, in milliseconds.

The example path and credentials are placeholders. Configure values for your own environment and keep secrets out of source control.

### 4. Start the dashboard

From `src/Frontend/machine-monitoring-ui`:

```bash
npm install
npm run dev
```

Open the local URL printed by Vite (commonly `http://localhost:5173`).

## Verify Offline Buffering

The following manual test can be used to exercise the agent's local outbox:

1. Start Kafka, the backend API, the agent, and the frontend.
2. Stop the Kafka service using the service name defined in your Compose file. For example:

   ```bash
   docker-compose stop kafka
   ```

3. Confirm that the agent reports the Kafka connection failure and stores telemetry in its local SQLite outbox.
4. Restart Kafka:

   ```bash
   docker-compose start kafka
   ```

5. Confirm that the agent publishes pending outbox messages after connectivity is restored.
6. Refresh the dashboard and check whether the buffered telemetry appears after it has been ingested.

The exact commands depend on the service names in `docker-compose.yml`.

## Prototype Scope and Limitations

This prototype focuses on demonstrating the main telemetry collection and processing flow. It does not implement every capability expected of a production monitoring platform.

- **Authentication and authorization:** The API uses the authentication approach currently implemented in the prototype. Production deployment would require an appropriate identity integration and role-based access controls.
- **Agent installation and lifecycle:** Native Windows Service hosting and installer packaging are not included in the current prototype.
- **Data retention and partitioning:** Automated retention jobs and SQL Server table partitioning are not implemented. Historical query limits are governed by the current application implementation.
- **Centralized logging:** The services use the logging configuration currently included in the project. A production environment would typically require centralized log collection, monitoring, and alerting.
- **Caching and ingestion optimization:** Telemetry is persisted using the current ingestion implementation. Dedicated live-state caching, ingestion batching, and a separate deduplication mechanism are not included.
- **Kafka topology and transport security:** The local setup is intended for development. Production use would require a broker topology, replication, access controls, and encrypted transport appropriate to the deployment environment.
- **Production operations:** High availability, capacity testing, deployment automation, backup and recovery, and operational runbooks are outside the current scope.

## Potential Future Improvements

Possible areas for further exploration include:

- Add a cache for frequently requested current machine state.
- Evaluate batched database writes for higher ingestion throughput.
- Introduce time-based table partitioning and automated data-retention policies.
- Add an appropriate machine identity and authentication mechanism.
- Improve duplicate-message handling and document delivery guarantees across the agent outbox and Kafka pipeline.
- Add automated tests, load tests, health checks, and operational metrics.
- Package the agent for managed installation and updates on Windows workstations.

## Disclaimer

This repository is a technical prototype for learning, experimentation, and portfolio demonstration. It is provided as-is, without a guarantee of production suitability. Review the implementation, configuration, dependencies, and security requirements before using it in any real environment.
