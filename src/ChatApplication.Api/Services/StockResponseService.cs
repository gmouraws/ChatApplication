using ChatApplication.Api.Hubs;
using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace ChatApplication.Api.Services;

public class StockResponseService : BackgroundService
{
    private readonly ILogger<StockResponseService> _logger;
    private readonly IHubContext<ChatHub> _hubContext;
    private IConnection? _connection;
    private IModel? _channel;

    public StockResponseService(ILogger<StockResponseService> logger, IHubContext<ChatHub> hubContext)
    {
        _logger = logger;
        _hubContext = hubContext;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("StockResponseService starting...");

        try
        {
            // Setup RabbitMQ connection
            var factory = new ConnectionFactory() { HostName = "rabbitmq" };
            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();

            _channel.QueueDeclare(queue: "stock_responses", durable: true, exclusive: false, autoDelete: false, arguments: null);

            var consumer = new EventingBasicConsumer(_channel);
            consumer.Received += async (model, ea) =>
            {
                try
                {
                    var body = ea.Body.ToArray();
                    var message = Encoding.UTF8.GetString(body);
                    _logger.LogInformation("Received stock response: {Message}", message);

                    var response = JsonSerializer.Deserialize<StockResponse>(message);
                    if (response != null)
                    {
                        // Send to SignalR
                        await _hubContext.Clients.Group($"ChatRoom_{response.ChatRoomId}")
                            .SendAsync("ReceiveMessage", "StockBot", response.Message, DateTime.UtcNow);
                        
                        _logger.LogInformation("Sent stock response to chat: {Message}", response.Message);
                    }

                    _channel.BasicAck(deliveryTag: ea.DeliveryTag, multiple: false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing stock response");
                }
            };

            _channel.BasicConsume(queue: "stock_responses", autoAck: false, consumer: consumer);
            _logger.LogInformation("StockResponseService started successfully");

            // Keep running
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(1000, stoppingToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in StockResponseService");
        }
    }

    public override void Dispose()
    {
        _channel?.Close();
        _connection?.Close();
        base.Dispose();
    }
}

public class StockResponse
{
    public string Symbol { get; set; } = "";
    public decimal Price { get; set; }
    public Guid ChatRoomId { get; set; }
    public Guid RequestId { get; set; }
    public string Message { get; set; } = "";
}
