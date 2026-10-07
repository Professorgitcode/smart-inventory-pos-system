using backend.Application.Currencies.Models;

namespace backend.Application.Currencies.Abstractions;

public interface IExchangeRateProvider
{
    string Name { get; }

    Task<List<ExchangeRateData>> GetRatesAsync(
        string baseCurrencyCode,
        CancellationToken cancellationToken = default
    );
}