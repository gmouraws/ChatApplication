using ChatApplication.Core.Interfaces;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace ChatApplication.Bot;

public class StockBotWorker : BackgroundService
{
    private readonly ILogger<StockBotWorker> _logger;
    private readonly IServiceProvider _serviceProvider;
    private IConnection? _connection;
    private IModel? _channel;

    public StockBotWorker(ILogger<StockBotWorker> logger, IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Stock Bot Worker started at: {time}", DateTimeOffset.Now);

        // Setup RabbitMQ connection
        var factory = new ConnectionFactory() { HostName = "rabbitmq" };
        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        _channel.QueueDeclare(queue: "stock_requests", durable: true, exclusive: false, autoDelete: false, arguments: null);
        _channel.QueueDeclare(queue: "stock_responses", durable: true, exclusive: false, autoDelete: false, arguments: null);

        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += async (model, ea) =>
        {
            try
            {
                var body = ea.Body.ToArray();
                var message = Encoding.UTF8.GetString(body);
                var request = JsonSerializer.Deserialize<StockRequest>(message);

                if (request != null)
                {
                    await ProcessStockRequest(request);
                }

                _channel.BasicAck(deliveryTag: ea.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing stock request");
            }
        };

        _channel.BasicConsume(queue: "stock_requests", autoAck: false, consumer: consumer);

        // Keep running
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(1000, stoppingToken);
        }
    }

    private async Task ProcessStockRequest(StockRequest request)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var stockService = scope.ServiceProvider.GetRequiredService<IStockService>();

            var quote = await stockService.GetStockQuoteAsync(request.Symbol);
            
            if (quote != null)
            {
                var response = new StockResponse
                {
                    Symbol = quote.Symbol,
                    Price = quote.Price,
                    ChatRoomId = request.ChatRoomId,
                    RequestId = request.RequestId,
                    Message = $"{quote.Symbol} quote is ${quote.Price:F2} per share"
                };

                // Send response back
                var responseJson = JsonSerializer.Serialize(response);
                var responseBody = Encoding.UTF8.GetBytes(responseJson);

                _channel.BasicPublish(exchange: "", routingKey: "stock_responses", basicProperties: null, body: responseBody);
                
                _logger.LogInformation("Stock quote sent: {Symbol} = ${Price}", quote.Symbol, quote.Price);
            }
            else
            {
                _logger.LogWarning("No quote found for symbol: {Symbol}", request.Symbol);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing stock request for symbol: {Symbol}", request.Symbol);
        }
    }

    public override void Dispose()
    {
        _channel?.Close();
        _connection?.Close();
        base.Dispose();
    }
}

public class StockRequest
{
    public string Symbol { get; set; } = "";
    public Guid ChatRoomId { get; set; }
    public Guid RequestId { get; set; }
}

public class StockResponse
{
    public string Symbol { get; set; } = "";
    public decimal Price { get; set; }
    public Guid ChatRoomId { get; set; }
    public Guid RequestId { get; set; }
    public string Message { get; set; } = "";
}
