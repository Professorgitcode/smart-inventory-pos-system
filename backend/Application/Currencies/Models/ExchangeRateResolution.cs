using backend.Domain.Entities;

namespace backend.Application.Currencies.Models;

public class ExchangeRateResolution
{
    // ====================================
    // RESOLVED EXCHANGE RATE
    // ====================================

    public ExchangeRate Rate { get; init; } = null!;

    // ====================================
    // RESOLUTION SOURCE
    // ====================================

    // True when the rate came from the local database
    // rather than being obtained from the external provider.
    public bool IsCached { get; init; }

    // ====================================
    // CACHE FRESHNESS
    // ====================================

    // Indicates whether the cached rate satisfies
    // the configured maximum cache age.
    public bool IsFresh { get; init; }

    // How old the stored rate was when it was resolved.
    public TimeSpan Age { get; init; }
}