using ChatApplication.Core.Entities;

namespace ChatApplication.Core.Interfaces;

public interface IStockService
{
    Task<StockQuote?> GetStockQuoteAsync(string symbol);
    Task<StockQuote> SaveStockQuoteAsync(StockQuote stockQuote);
    Task<IEnumerable<StockQuote>> GetRecentQuotesAsync(string symbol, int count = 10);
}

