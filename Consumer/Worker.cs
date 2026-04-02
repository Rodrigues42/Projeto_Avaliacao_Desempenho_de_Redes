using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Consumer;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;

    public Worker(ILogger<Worker> logger)
    {
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory { HostName = Environment.GetEnvironmentVariable("RabbitMqHost") ?? "localhost" };
        
        using var connection = factory.CreateConnection();
        using var channel = connection.CreateModel();

        channel.QueueDeclare(queue: "iot_logs", durable: true, exclusive: false, autoDelete: false, arguments: null);

        var consumer = new EventingBasicConsumer(channel);
        consumer.Received += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            
            // Simula o tempo de I/O de salvar num banco de dados real
            // Como limitamos a CPU no Docker, se chegarem muitos logs, a fila vai crescer!
            await Task.Delay(50, stoppingToken); 

            // Para o relatório: Salve essas métricas em um arquivo CSV aqui
            _logger.LogInformation($"Processado. Atraso total: {(DateTime.UtcNow - JsonSerializer.Deserialize<LogData>(message).DeviceTimestamp).TotalMilliseconds} ms");

            channel.BasicAck(deliveryTag: ea.DeliveryTag, multiple: false);
        };

        channel.BasicConsume(queue: "iot_logs", autoAck: false, consumer: consumer);

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(1000, stoppingToken);
        }
    }
}

public class LogData
{
    public int DeviceId { get; set; }
    public DateTime DeviceTimestamp { get; set; }
    public DateTime GatewayTimestamp { get; set; }
    public string Payload { get; set; } = string.Empty;
}
