namespace backend.Infrastructure.ExternalServices.ExchangeRates;

public class ExchangeRateOptions
{
    // ====================================
    // OFFLINE CACHE POLICY
    // ====================================

    // Maximum amount of time a cached exchange rate
    // may be used when the external provider is unavailable.
    public TimeSpan MaximumCacheAge { get; set; } =
        TimeSpan.FromHours(24);
}