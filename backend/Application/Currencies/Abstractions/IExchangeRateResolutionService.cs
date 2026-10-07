using backend.Application.Currencies.Models;

namespace backend.Application.Currencies.Abstractions;

public interface IExchangeRateResolutionService
{
    Task<ExchangeRateResolution> ResolveAsync(
        string baseCurrencyCode,
        string quoteCurrencyCode,
        CancellationToken cancellationToken = default
    );
}