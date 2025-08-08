using ChatApplication.Core.Entities;
using ChatApplication.Infrastructure.Data;
using ChatApplication.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using System.Net;

namespace ChatApplication.Tests.Unit;

public class StockServiceTests
{
    private ChatDbContext GetInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<ChatDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new ChatDbContext(options);
    }

    private Mock<HttpMessageHandler> CreateMockHttpMessageHandler(string responseContent, HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        var mockHandler = new Mock<HttpMessageHandler>();
        
        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = statusCode,
                Content = new StringContent(responseContent)
            });

        return mockHandler;
    }

    [Fact]
    public async Task GetStockQuoteAsync_ShouldReturnStockQuote_WhenValidCsvReceived()
    {
        // Arrange
        using var context = GetInMemoryContext();
        var mockLogger = new Mock<ILogger<StockService>>();
        
        var csvResponse = "Symbol,Date,Time,Open,High,Low,Close,Volume\nAAPL.US,2024-01-15,16:00:00,150.00,155.00,149.00,154.50,1000000";
        var mockHandler = CreateMockHttpMessageHandler(csvResponse);
        var httpClient = new HttpClient(mockHandler.Object);
        
        var service = new StockService(httpClient, context, mockLogger.Object);

        // Act
        var result = await service.GetStockQuoteAsync("AAPL.US");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("AAPL.US", result.Symbol);
        Assert.Equal(154.50m, result.Price);
        Assert.Equal(154.50m, result.Close);
        Assert.Equal(150.00m, result.Open);
        Assert.Equal(155.00m, result.High);
        Assert.Equal(149.00m, result.Low);
        Assert.Equal(1000000, result.Volume);
    }

    [Fact]
    public async Task GetStockQuoteAsync_ShouldReturnNull_WhenInvalidCsvReceived()
    {
        // Arrange
        using var context = GetInMemoryContext();
        var mockLogger = new Mock<ILogger<StockService>>();
        
        var invalidCsvResponse = "Invalid CSV content";
        var mockHandler = CreateMockHttpMessageHandler(invalidCsvResponse);
        var httpClient = new HttpClient(mockHandler.Object);
        
        var service = new StockService(httpClient, context, mockLogger.Object);

        // Act
        var result = await service.GetStockQuoteAsync("INVALID");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetStockQuoteAsync_ShouldReturnNull_WhenHttpRequestFails()
    {
        // Arrange
        using var context = GetInMemoryContext();
        var mockLogger = new Mock<ILogger<StockService>>();
        
        var mockHandler = CreateMockHttpMessageHandler("", HttpStatusCode.NotFound);
        var httpClient = new HttpClient(mockHandler.Object);
        
        var service = new StockService(httpClient, context, mockLogger.Object);

        // Act
        var result = await service.GetStockQuoteAsync("NOTFOUND");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task SaveStockQuoteAsync_ShouldSaveQuoteToDatabase()
    {
        // Arrange
        using var context = GetInMemoryContext();
        var mockLogger = new Mock<ILogger<StockService>>();
        var httpClient = new HttpClient();
        
        var service = new StockService(httpClient, context, mockLogger.Object);
        
        var stockQuote = new StockQuote
        {
            Symbol = "TEST",
            Price = 100.00m,
            Date = DateTime.Today,
            Time = TimeSpan.FromHours(16),
            Open = 99.00m,
            High = 101.00m,
            Low = 98.00m,
            Close = 100.00m,
            Volume = 500000
        };

        // Act
        var result = await service.SaveStockQuoteAsync(stockQuote);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(stockQuote.Symbol, result.Symbol);
        
        var savedQuote = await context.StockQuotes.FindAsync(result.Id);
        Assert.NotNull(savedQuote);
        Assert.Equal("TEST", savedQuote.Symbol);
    }

    [Fact]
    public async Task GetRecentQuotesAsync_ShouldReturnQuotesInDescendingOrder()
    {
        // Arrange
        using var context = GetInMemoryContext();
        var mockLogger = new Mock<ILogger<StockService>>();
        var httpClient = new HttpClient();
        
        var service = new StockService(httpClient, context, mockLogger.Object);
        
        // Create test quotes with different timestamps
        var quotes = new[]
        {
            new StockQuote { Symbol = "TEST", Price = 100m, CreatedAt = DateTime.UtcNow.AddMinutes(-3) },
            new StockQuote { Symbol = "TEST", Price = 101m, CreatedAt = DateTime.UtcNow.AddMinutes(-2) },
            new StockQuote { Symbol = "TEST", Price = 102m, CreatedAt = DateTime.UtcNow.AddMinutes(-1) },
            new StockQuote { Symbol = "OTHER", Price = 200m, CreatedAt = DateTime.UtcNow }
        };

        context.StockQuotes.AddRange(quotes);
        await context.SaveChangesAsync();

        // Act
        var result = await service.GetRecentQuotesAsync("TEST", 5);

        // Assert
        var quoteList = result.ToList();
        Assert.Equal(3, quoteList.Count);
        Assert.Equal(102m, quoteList[0].Price); // Most recent first
        Assert.Equal(101m, quoteList[1].Price);
        Assert.Equal(100m, quoteList[2].Price);
    }

    [Fact]
    public async Task GetRecentQuotesAsync_ShouldLimitResults_WhenCountSpecified()
    {
        // Arrange
        using var context = GetInMemoryContext();
        var mockLogger = new Mock<ILogger<StockService>>();
        var httpClient = new HttpClient();
        
        var service = new StockService(httpClient, context, mockLogger.Object);
        
        // Create 10 test quotes
        for (int i = 0; i < 10; i++)
        {
            context.StockQuotes.Add(new StockQuote 
            { 
                Symbol = "TEST", 
                Price = 100 + i, 
                CreatedAt = DateTime.UtcNow.AddMinutes(-i) 
            });
        }

        await context.SaveChangesAsync();

        // Act
        var result = await service.GetRecentQuotesAsync("TEST", 5);

        // Assert
        Assert.Equal(5, result.Count());
    }

    [Fact]
    public async Task GetStockQuoteAsync_ShouldHandleEmptyResponse()
    {
        // Arrange
        using var context = GetInMemoryContext();
        var mockLogger = new Mock<ILogger<StockService>>();
        
        var emptyResponse = "";
        var mockHandler = CreateMockHttpMessageHandler(emptyResponse);
        var httpClient = new HttpClient(mockHandler.Object);
        
        var service = new StockService(httpClient, context, mockLogger.Object);

        // Act
        var result = await service.GetStockQuoteAsync("EMPTY");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetStockQuoteAsync_ShouldHandleHeaderOnlyResponse()
    {
        // Arrange
        using var context = GetInMemoryContext();
        var mockLogger = new Mock<ILogger<StockService>>();
        
        var headerOnlyResponse = "Symbol,Date,Time,Open,High,Low,Close,Volume";
        var mockHandler = CreateMockHttpMessageHandler(headerOnlyResponse);
        var httpClient = new HttpClient(mockHandler.Object);
        
        var service = new StockService(httpClient, context, mockLogger.Object);

        // Act
        var result = await service.GetStockQuoteAsync("HEADERONLY");

        // Assert
        Assert.Null(result);
    }
}

