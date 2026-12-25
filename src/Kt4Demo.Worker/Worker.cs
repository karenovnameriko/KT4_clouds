using System.Text.Json;
using Npgsql;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Kt4Demo.Worker;

public class Worker(ILogger<Worker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "rabbitmq",
            UserName = Environment.GetEnvironmentVariable("RABBITMQ_USER") ?? "campusboard",
            Password = Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD")!
        };

        var dbConnection = new NpgsqlConnectionStringBuilder
        {
            Host = Environment.GetEnvironmentVariable("DB_HOST") ?? "postgres",
            Database = Environment.GetEnvironmentVariable("POSTGRES_DB")!,
            Username = Environment.GetEnvironmentVariable("POSTGRES_USER")!,
            Password = Environment.GetEnvironmentVariable("POSTGRES_PASSWORD")!
        }.ConnectionString;

        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(
            cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            "documents", durable: true, exclusive: false, autoDelete: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, args) =>
        {
            var message = JsonSerializer.Deserialize<DocumentCreated>(
                args.Body.ToArray());

            if (message is null)
                return;

            await using var db = new NpgsqlConnection(dbConnection);
            await db.OpenAsync(stoppingToken);

            await using var command = new NpgsqlCommand("""
                UPDATE documents
                SET status = 'Processed'
                WHERE id = @id;
                """, db);

            command.Parameters.AddWithValue("id", message.DocumentId);
            var count = await command.ExecuteNonQueryAsync(stoppingToken);

            logger.LogInformation(
                "TraceId {TraceId}: Document {Id}: updated rows = {Count}",
                message.TraceId, message.DocumentId, count);

            await channel.BasicAckAsync(args.DeliveryTag, false, stoppingToken);
        };

        await channel.BasicConsumeAsync(
            "documents", autoAck: false, consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation("Document worker started");
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private sealed record DocumentCreated(Guid DocumentId, string TraceId);
}
