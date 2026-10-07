using backend.Application.Common.Abstractions;
using backend.Application.Currencies.Abstractions;
using backend.Application.Currencies.Models;
using backend.Infrastructure.ExternalServices.ExchangeRates;
using Microsoft.Extensions.Options;

namespace backend.Application.Currencies.Services;

public class ExchangeRateResolutionService : IExchangeRateResolutionService
{
    private readonly IExchangeRateSyncService _syncService;
    private readonly IExchangeRateRepository _exchangeRateRepository;
    private readonly IClock _clock;
    private readonly ExchangeRateOptions _options;

    public ExchangeRateResolutionService(
        IExchangeRateSyncService syncService,
        IExchangeRateRepository exchangeRateRepository,
        IClock clock,
        IOptions<ExchangeRateOptions> options)
    {
        _syncService = syncService;
        _exchangeRateRepository = exchangeRateRepository;
        _clock = clock;
        _options = options.Value;
    }

    // ====================================
    // RESOLVE EXCHANGE RATE
    // ====================================

    public async Task<ExchangeRateResolution> ResolveAsync(
        string baseCurrencyCode,
        string quoteCurrencyCode,
        CancellationToken cancellationToken = default)
    {
        ValidateCurrencyCodes(
            baseCurrencyCode,
            quoteCurrencyCode
        );

        var normalizedBaseCurrency =
            baseCurrencyCode.Trim().ToUpperInvariant();

        var normalizedQuoteCurrency =
            quoteCurrencyCode.Trim().ToUpperInvariant();

        // ====================================
        // TRY LIVE PROVIDER FIRST
        // ====================================

        try
        {
            var synchronizedRates =
                await _syncService.SynchronizeAsync(
                    normalizedBaseCurrency,
                    cancellationToken
                );

            var requestedRate =
                synchronizedRates.FirstOrDefault(rate =>
                    rate.BaseCurrencyCode.Equals(
                        normalizedBaseCurrency,
                        StringComparison.OrdinalIgnoreCase) &&
                    rate.QuoteCurrencyCode.Equals(
                        normalizedQuoteCurrency,
                        StringComparison.OrdinalIgnoreCase));

            if (requestedRate is not null)
            {
                return new ExchangeRateResolution
                {
                    Rate = requestedRate,
                    IsCached = false,
                    IsFresh = true,
                    Age = CalculateAge(
                        requestedRate.RetrievedAt
                    )
                };
            }
        }
        catch (OperationCanceledException)
        {
            // Cancellation must never become an offline-cache fallback.
            throw;
        }
        catch
        {
            // Provider failure is handled by the offline-cache policy below.
        }

        // ====================================
        // FALL BACK TO CACHED RATE
        // ====================================

        var cachedRate =
            await _exchangeRateRepository.GetLatestAsync(
                normalizedBaseCurrency,
                normalizedQuoteCurrency
            );

        if (cachedRate is null)
        {
            throw new InvalidOperationException(
                $"No exchange rate is available for " +
                $"{normalizedBaseCurrency}/{normalizedQuoteCurrency}."
            );
        }

        var age =
            CalculateAge(cachedRate.RetrievedAt);

        // ====================================
        // VALIDATE CACHE TIMESTAMP
        // ====================================

        if (age < TimeSpan.Zero)
        {
            throw new InvalidOperationException(
                $"Cached exchange rate for " +
                $"{normalizedBaseCurrency}/{normalizedQuoteCurrency} " +
                "has an invalid future retrieval timestamp."
            );
        }

        // ====================================
        // VALIDATE CACHE FRESHNESS
        // ====================================

        if (age > _options.MaximumCacheAge)
        {
            throw new InvalidOperationException(
                $"Cached exchange rate for " +
                $"{normalizedBaseCurrency}/{normalizedQuoteCurrency} " +
                "has expired."
            );
        }

        // ====================================
        // RETURN FRESH CACHED RATE
        // ====================================

        return new ExchangeRateResolution
        {
            Rate = cachedRate,
            IsCached = true,
            IsFresh = true,
            Age = age
        };
    }

    // ====================================
    // CALCULATE RATE AGE
    // ====================================

    private TimeSpan CalculateAge(
        DateTime retrievedAt)
    {
        return _clock.Now - retrievedAt;
    }

    // ====================================
    // VALIDATE CURRENCY CODES
    // ====================================

    private static void ValidateCurrencyCodes(
        string baseCurrencyCode,
        string quoteCurrencyCode)
    {
        if (string.IsNullOrWhiteSpace(baseCurrencyCode))
        {
            throw new ArgumentException(
                "Base currency code is required.",
                nameof(baseCurrencyCode)
            );
        }

        if (string.IsNullOrWhiteSpace(quoteCurrencyCode))
        {
            throw new ArgumentException(
                "Quote currency code is required.",
                nameof(quoteCurrencyCode)
            );
        }

        if (baseCurrencyCode.Trim().Length != 3)
        {
            throw new ArgumentException(
                "Base currency code must contain exactly 3 characters.",
                nameof(baseCurrencyCode)
            );
        }

        if (quoteCurrencyCode.Trim().Length != 3)
        {
            throw new ArgumentException(
                "Quote currency code must contain exactly 3 characters.",
                nameof(quoteCurrencyCode)
            );
        }

        if (string.Equals(
                baseCurrencyCode.Trim(),
                quoteCurrencyCode.Trim(),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "Base and quote currencies must be different."
            );
        }
    }
}