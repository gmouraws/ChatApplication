namespace ChatApplication.Core.Interfaces;

public interface IMessageBrokerService
{
    Task PublishStockRequestAsync(string stockSymbol, Guid chatRoomId, Guid requestId);
    Task PublishStockResponseAsync(string stockSymbol, decimal price, Guid chatRoomId, Guid requestId);
    Task SubscribeToStockRequestsAsync(Func<string, Guid, Guid, Task> handler);
    Task SubscribeToStockResponsesAsync(Func<string, decimal, Guid, Guid, Task> handler);
    void Dispose();
}

