using ChatApplication.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace ChatApplication.Infrastructure.Services;

public class RabbitMQService : IMessageBrokerService, IDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly ILogger<RabbitMQService> _logger;
    private const string StockRequestQueue = "stock_requests";
    private const string StockResponseQueue = "stock_responses";

    public RabbitMQService(IConfiguration configuration, ILogger<RabbitMQService> logger)
    {
        _logger = logger;
        
        var factory = new ConnectionFactory()
        {
            HostName = configuration.GetConnectionString("RabbitMQ") ?? "localhost",
            UserName = configuration["RabbitMQ:Username"] ?? "guest",
            Password = configuration["RabbitMQ:Password"] ?? "guest",
            Port = int.Parse(configuration["RabbitMQ:Port"] ?? "5672")
        };

        try
        {
            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();

            _channel.QueueDeclare(queue: StockRequestQueue, durable: true, exclusive: false, autoDelete: false, arguments: null);
            _channel.QueueDeclare(queue: StockResponseQueue, durable: true, exclusive: false, autoDelete: false, arguments: null);

            _logger.LogInformation("RabbitMQ connection established successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to establish RabbitMQ connection");
            throw;
        }
    }

    public async Task PublishStockRequestAsync(string stockSymbol, Guid chatRoomId, Guid requestId)
    {
        var request = new
        {
            Symbol = stockSymbol,
            ChatRoomId = chatRoomId,
            RequestId = requestId,
            Timestamp = DateTime.UtcNow
        };

        var message = JsonSerializer.Serialize(request);
        var body = Encoding.UTF8.GetBytes(message);

        var properties = _channel.CreateBasicProperties();
        properties.Persistent = true;

        _channel.BasicPublish(exchange: "", routingKey: StockRequestQueue, basicProperties: properties, body: body);
        
        _logger.LogInformation("Published stock request for symbol: {Symbol}, RequestId: {RequestId}", stockSymbol, requestId);
        await Task.CompletedTask;
    }

    public async Task PublishStockResponseAsync(string stockSymbol, decimal price, Guid chatRoomId, Guid requestId)
    {
        var response = new
        {
            Symbol = stockSymbol,
            Price = price,
            ChatRoomId = chatRoomId,
            RequestId = requestId,
            Success = true,
            Timestamp = DateTime.UtcNow
        };

        var message = JsonSerializer.Serialize(response);
        var body = Encoding.UTF8.GetBytes(message);

        var properties = _channel.CreateBasicProperties();
        properties.Persistent = true;

        _channel.BasicPublish(exchange: "", routingKey: StockResponseQueue, basicProperties: properties, body: body);
        
        _logger.LogInformation("Published stock response for symbol: {Symbol}, Price: {Price}, RequestId: {RequestId}", stockSymbol, price, requestId);
        await Task.CompletedTask;
    }

    public async Task SubscribeToStockRequestsAsync(Func<string, Guid, Guid, Task> handler)
    {
        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += async (model, ea) =>
        {
            try
            {
                var body = ea.Body.ToArray();
                var message = Encoding.UTF8.GetString(body);
                var request = JsonSerializer.Deserialize<JsonElement>(message);

                var symbol = request.GetProperty("Symbol").GetString() ?? "";
                var chatRoomId = Guid.Parse(request.GetProperty("ChatRoomId").GetString() ?? "");
                var requestId = Guid.Parse(request.GetProperty("RequestId").GetString() ?? "");

                await handler(symbol, chatRoomId, requestId);
                _channel.BasicAck(deliveryTag: ea.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing stock request message");
                _channel.BasicNack(deliveryTag: ea.DeliveryTag, multiple: false, requeue: true);
            }
        };

        _channel.BasicConsume(queue: StockRequestQueue, autoAck: false, consumer: consumer);
        await Task.CompletedTask;
    }

    public async Task SubscribeToStockResponsesAsync(Func<string, decimal, Guid, Guid, Task> handler)
    {
        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += async (model, ea) =>
        {
            try
            {
                var body = ea.Body.ToArray();
                var message = Encoding.UTF8.GetString(body);
                var response = JsonSerializer.Deserialize<JsonElement>(message);

                var symbol = response.GetProperty("Symbol").GetString() ?? "";
                var price = response.GetProperty("Price").GetDecimal();
                var chatRoomId = Guid.Parse(response.GetProperty("ChatRoomId").GetString() ?? "");
                var requestId = Guid.Parse(response.GetProperty("RequestId").GetString() ?? "");

                await handler(symbol, price, chatRoomId, requestId);
                _channel.BasicAck(deliveryTag: ea.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing stock response message");
                _channel.BasicNack(deliveryTag: ea.DeliveryTag, multiple: false, requeue: true);
            }
        };

        _channel.BasicConsume(queue: StockResponseQueue, autoAck: false, consumer: consumer);
        await Task.CompletedTask;
    }

    public void Dispose()
    {
        _channel?.Close();
        _connection?.Close();
        _channel?.Dispose();
        _connection?.Dispose();
    }
}

