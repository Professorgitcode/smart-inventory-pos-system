using backend.Domain.Entities;

namespace backend.Application.Currencies.Abstractions;

public interface IExchangeRateSyncService
{
    Task<List<ExchangeRate>> SynchronizeAsync(
        string baseCurrencyCode,
        CancellationToken cancellationToken = default
    );
}
