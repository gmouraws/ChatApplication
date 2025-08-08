using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using ChatApplication.Core.Interfaces;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace ChatApplication.Infrastructure.Services
{
    public class StockRequestPublisher : IStockRequestPublisher
    {
        private readonly ILogger<StockRequestPublisher> _logger;

        public StockRequestPublisher(ILogger<StockRequestPublisher> logger)
        {
            _logger = logger;
        }

        public Task PublishStockRequestAsync(Guid chatRoomId, string symbol)
        {
            try
            {
                var factory = new ConnectionFactory() { HostName = "rabbitmq" };
                using var connection = factory.CreateConnection();
                using var channel = connection.CreateModel();

                channel.QueueDeclare(queue: "stock_requests", durable: true, exclusive: false, autoDelete: false, arguments: null);

                var request = new
                {
                    ChatRoomId = chatRoomId,
                    Symbol = symbol,
                    RequestId = Guid.NewGuid()
                };

                var message = JsonSerializer.Serialize(request);
                var body = Encoding.UTF8.GetBytes(message);

                channel.BasicPublish(exchange: "",
                    routingKey: "stock_requests",
                    basicProperties: null,
                    body: body);

                _logger.LogInformation("Published stock request: {Message}", message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error publishing stock request");
            }

            return Task.CompletedTask;
        }
    }

}
