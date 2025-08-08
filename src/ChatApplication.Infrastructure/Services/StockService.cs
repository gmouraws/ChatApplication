using ChatApplication.Core.Entities;
using ChatApplication.Core.Interfaces;
using ChatApplication.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace ChatApplication.Infrastructure.Services;

public class StockService : IStockService
{
    private readonly HttpClient _httpClient;
    private readonly ChatDbContext _context;
    private readonly ILogger<StockService> _logger;

    public StockService(HttpClient httpClient, ChatDbContext context, ILogger<StockService> logger)
    {
        _httpClient = httpClient;
        _context = context;
        _logger = logger;
    }

    public async Task<StockQuote?> GetStockQuoteAsync(string symbol)
    {
        try
        {
            var url = $"https://stooq.com/q/l/?s={symbol}&f=sd2t2ohlcv&h&e=csv";
            _logger.LogInformation("Fetching stock quote for symbol: {Symbol} from URL: {Url}", symbol, url);

            var response = await _httpClient.GetStringAsync(url);
            
            if (string.IsNullOrWhiteSpace(response))
            {
                _logger.LogWarning("Empty response received for symbol: {Symbol}", symbol);
                return null;
            }

            var lines = response.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            
            if (lines.Length < 2)
            {
                _logger.LogWarning("Invalid CSV format received for symbol: {Symbol}", symbol);
                return null;
            }

            var dataLine = lines[1];
            var fields = dataLine.Split(',');

            if (fields.Length < 8)
            {
                _logger.LogWarning("Insufficient data fields in CSV for symbol: {Symbol}", symbol);
                return null;
            }

            var stockQuote = new StockQuote
            {
                Symbol = fields[0].Trim(),
                Date = DateTime.ParseExact(fields[1], "yyyy-MM-dd", CultureInfo.InvariantCulture),
                Time = TimeSpan.ParseExact(fields[2], @"hh\:mm\:ss", CultureInfo.InvariantCulture),
                Open = decimal.Parse(fields[3], CultureInfo.InvariantCulture),
                High = decimal.Parse(fields[4], CultureInfo.InvariantCulture),
                Low = decimal.Parse(fields[5], CultureInfo.InvariantCulture),
                Close = decimal.Parse(fields[6], CultureInfo.InvariantCulture),
                Volume = long.Parse(fields[7], CultureInfo.InvariantCulture)
            };

            stockQuote.Price = stockQuote.Close;

            _logger.LogInformation("Successfully parsed stock quote for {Symbol}: Price={Price}", symbol, stockQuote.Price);
            
            return await SaveStockQuoteAsync(stockQuote);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error while fetching stock quote for symbol: {Symbol}", symbol);
            return null;
        }
        catch (FormatException ex)
        {
            _logger.LogError(ex, "Format error while parsing stock quote for symbol: {Symbol}", symbol);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while fetching stock quote for symbol: {Symbol}", symbol);
            return null;
        }
    }

    public async Task<StockQuote> SaveStockQuoteAsync(StockQuote stockQuote)
    {
        _context.StockQuotes.Add(stockQuote);
        await _context.SaveChangesAsync();
        return stockQuote;
    }

    public async Task<IEnumerable<StockQuote>> GetRecentQuotesAsync(string symbol, int count = 10)
    {
        return await _context.StockQuotes
            .Where(sq => sq.Symbol == symbol)
            .OrderByDescending(sq => sq.CreatedAt)
            .Take(count)
            .ToListAsync();
    }
}

