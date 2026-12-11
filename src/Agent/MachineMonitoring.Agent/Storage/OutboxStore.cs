using MachineMonitoring.Agent.Models;
using Microsoft.Data.Sqlite;

namespace MachineMonitoring.Agent.Storage;

public class OutboxStore
{
    private readonly string _connectionString;
    private const int MaxOutboxRows = 10000;

    public OutboxStore(string dbPath = "outbox.db")
    {
        _connectionString = $"Data Source={dbPath}";
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using(var walCmd = connection.CreateCommand())
        {
            walCmd.CommandText = "PRAGMA journal_mode=WAL;";
            walCmd.ExecuteNonQuery();
        }

        var command = connection.CreateCommand();
        command.CommandText = @"
            CREATE TABLE IF NOT EXISTS Outbox (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                PayloadJson TEXT NOT NULL,
                CreatedAt TEXT NOT NULL
            );";
        command.ExecuteNonQuery();
    }

    public async Task EnqueueAsync(string payloadJson)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        using(var countCmd = connection.CreateCommand())
        {
            countCmd.CommandText = "SELECT COUNT(*) FROM Outbox;";
            var count = Convert.ToInt32(await countCmd.ExecuteScalarAsync());

            if (count >= MaxOutboxRows)
            {
                using var pruneCmd = connection.CreateCommand();
                pruneCmd.CommandText = "DELETE FROM Outbox WHERE Id IN (SELECT Id FROM Outbox ORDER BY Id ASC LIMIT 1000);";
                await pruneCmd.ExecuteNonQueryAsync();
            }
        }

        var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO Outbox (PayloadJson, CreatedAt) 
            VALUES ($payload, $createdAt);";
        command.Parameters.AddWithValue("$payload", payloadJson);
        command.Parameters.AddWithValue("$createdAt", DateTime.UtcNow.ToString("o"));

        await command.ExecuteNonQueryAsync();
    }

    public async Task<List<OutboxMessage>> GetPendingAsync(int batchSize = 50)
    {
        var messages = new List<OutboxMessage>();
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT Id, PayloadJson, CreatedAt 
            FROM Outbox 
            ORDER BY Id ASC 
            LIMIT $limit;";
        command.Parameters.AddWithValue("$limit", batchSize);

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            messages.Add(new OutboxMessage
            {
                Id = reader.GetInt64(0),
                PayloadJson = reader.GetString(1),
                CreatedAt = DateTime.Parse(reader.GetString(2))
            });
        }

        return messages;
    }

    public async Task DeleteAsync(long id)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Outbox WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);

        await command.ExecuteNonQueryAsync();
    }
}