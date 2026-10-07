using backend.Domain.Entities;

namespace backend.Application.Currencies.Abstractions;

public interface IExchangeRateService
{
    Task<ExchangeRate?> GetLatestRateAsync(
        string baseCurrencyCode,
        string quoteCurrencyCode
    );

    Task<List<ExchangeRate>> GetRateHistoryAsync(
        string baseCurrencyCode,
        string quoteCurrencyCode
    );

    Task<ExchangeRate> AddRateAsync(
        string baseCurrencyCode,
        string quoteCurrencyCode,
        decimal rate,
        string source,
        DateTime effectiveAt
    );
}