using backend.Domain.Entities;

namespace backend.Application.Currencies.Abstractions;

public interface IExchangeRateRepository
{
    Task<ExchangeRate?> GetByIdAsync(int id);

    Task<ExchangeRate?> GetLatestAsync(
        string baseCurrencyCode,
        string quoteCurrencyCode
    );

    Task<List<ExchangeRate>> GetHistoryAsync(
        string baseCurrencyCode,
        string quoteCurrencyCode
    );

    Task AddAsync(ExchangeRate exchangeRate);

    Task SaveChangesAsync();
}