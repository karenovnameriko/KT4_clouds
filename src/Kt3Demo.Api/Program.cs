using System.Text.Json;
using System.Diagnostics;
using Prometheus;
using Npgsql;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddJsonConsole();

var connectionString = new NpgsqlConnectionStringBuilder
{
    Host = Environment.GetEnvironmentVariable("DB_HOST") ?? "postgres",
    Database = Environment.GetEnvironmentVariable("POSTGRES_DB")!,
    Username = Environment.GetEnvironmentVariable("POSTGRES_USER")!,
    Password = Environment.GetEnvironmentVariable("POSTGRES_PASSWORD")!,
    Timeout = 3,
    CommandTimeout = 3
}.ConnectionString;

var rabbitFactory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "rabbitmq",
    UserName = Environment.GetEnvironmentVariable("RABBITMQ_USER") ?? "campusboard",
    Password = Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD")!
};

var app = builder.Build();

app.Use(async (context, next) =>
{
    var traceId = Activity.Current?.TraceId.ToString()
        ?? context.TraceIdentifier;

    context.Response.Headers["X-Trace-Id"] = traceId;

    using (app.Logger.BeginScope(new Dictionary<string, object>
    {
        ["trace_id"] = traceId
    }))
    {
        await next();
    }
});

app.UseHttpMetrics();
app.MapMetrics();

await using (var db = new NpgsqlConnection(connectionString))
{
    await db.OpenAsync();
    await using var command = new NpgsqlCommand("""
        CREATE TABLE IF NOT EXISTS documents (
            id UUID PRIMARY KEY,
            title VARCHAR(200) NOT NULL,
            content TEXT NOT NULL,
            status VARCHAR(30) NOT NULL DEFAULT 'Created',
            created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
        );
        """, db);
    await command.ExecuteNonQueryAsync();
}

app.MapGet("/", () => Results.Ok(new { Application = "CampusBoard API" }));
app.MapGet("/health", () => Results.Ok(new { Status = "Healthy" }));

app.MapPost("/api/documents", async (CreateDocumentRequest request, HttpContext context) =>
{
    if (string.IsNullOrWhiteSpace(request.Title) ||
        request.Title.Length > 200 ||
        string.IsNullOrWhiteSpace(request.Content))
        return Results.BadRequest(new { Error = "Title and content are required." });

    var id = Guid.NewGuid();

    await using (var db = new NpgsqlConnection(connectionString))
    {
        await db.OpenAsync();
        await using var command = new NpgsqlCommand("""
            INSERT INTO documents (id, title, content)
            VALUES (@id, @title, @content);
            """, db);

        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("title", request.Title.Trim());
        command.Parameters.AddWithValue("content", request.Content.Trim());
        await command.ExecuteNonQueryAsync();
    }

    await using (var connection = await rabbitFactory.CreateConnectionAsync())
    await using (var channel = await connection.CreateChannelAsync())
    {
        await channel.QueueDeclareAsync(
            "documents", durable: true, exclusive: false, autoDelete: false);

        var body = JsonSerializer.SerializeToUtf8Bytes(new DocumentCreated(id, Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier));

        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: "documents",
            mandatory: false,
            basicProperties: new BasicProperties { Persistent = true },
            body: body);
    }

    return Results.Created($"/api/documents/{id}", new
    {
        Id = id,
        Title = request.Title.Trim(),
        Status = "Created"
    });
});

app.MapGet("/api/documents/{id:guid}", async (Guid id) =>
{
    await using var db = new NpgsqlConnection(connectionString);
    await db.OpenAsync();

    await using var command = new NpgsqlCommand("""
        SELECT id, title, content, status, created_at
        FROM documents WHERE id = @id;
        """, db);

    command.Parameters.AddWithValue("id", id);
    await using var reader = await command.ExecuteReaderAsync();

    if (!await reader.ReadAsync())
        return Results.NotFound();

    return Results.Ok(new DocumentResponse(
        reader.GetGuid(0), reader.GetString(1), reader.GetString(2),
        reader.GetString(3), reader.GetDateTime(4)));
});

app.Run();

public sealed record CreateDocumentRequest(string Title, string Content);
public sealed record DocumentCreated(Guid DocumentId, string TraceId);
public sealed record DocumentResponse(
    Guid Id, string Title, string Content, string Status, DateTime CreatedAt);

public partial class Program;
