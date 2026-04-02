using System.Text;
using System.Text.Json;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Configuração simples do RabbitMQ
var factory = new ConnectionFactory { HostName = Environment.GetEnvironmentVariable("RabbitMqHost") ?? "localhost" };
using var connection = factory.CreateConnection();
using var channel = connection.CreateModel();
channel.QueueDeclare(queue: "iot_logs", durable: true, exclusive: false, autoDelete: false, arguments: null);

app.MapPost("/api/logs", (LogData log) =>
{
    // Registra a hora que chegou no Gateway (para calcular latência depois)
    log.GatewayTimestamp = DateTime.UtcNow; 
    
    var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(log));
    
    // Publica na fila
    channel.BasicPublish(exchange: "", routingKey: "iot_logs", basicProperties: null, body: body);
    
    return Results.Accepted();
});

app.Run();

public class LogData
{
    public int DeviceId { get; set; }
    public DateTime DeviceTimestamp { get; set; }
    public DateTime GatewayTimestamp { get; set; }
    public string Payload { get; set; } = string.Empty;
}