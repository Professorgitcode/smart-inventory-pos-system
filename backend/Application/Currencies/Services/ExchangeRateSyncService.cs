using backend.Application.Currencies.Abstractions;
using backend.Application.Currencies.Models;
using backend.Domain.Entities;

namespace backend.Application.Currencies.Services;

public class ExchangeRateSyncService : IExchangeRateSyncService
{
    private readonly ICurrencyRepository _currencyRepository;
    private readonly IExchangeRateRepository _exchangeRateRepository;
    private readonly IExchangeRateProvider _exchangeRateProvider;

    public ExchangeRateSyncService(
        ICurrencyRepository currencyRepository,
        IExchangeRateRepository exchangeRateRepository,
        IExchangeRateProvider exchangeRateProvider)
    {
        _currencyRepository = currencyRepository;
        _exchangeRateRepository = exchangeRateRepository;
        _exchangeRateProvider = exchangeRateProvider;
    }

    // ====================================
    // SYNCHRONIZE EXCHANGE RATES
    // ====================================

    public async Task<List<ExchangeRate>> SynchronizeAsync(
        string baseCurrencyCode,
        CancellationToken cancellationToken = default)
    {
        // ====================================
        // VALIDATE BASE CURRENCY CODE
        // ====================================

        if (string.IsNullOrWhiteSpace(baseCurrencyCode))
        {
            throw new ArgumentException(
                "Base currency code is required.",
                nameof(baseCurrencyCode));
        }

        if (baseCurrencyCode.Trim().Length != 3)
        {
            throw new ArgumentException(
                "Base currency code must contain exactly 3 characters.",
                nameof(baseCurrencyCode));
        }

        var normalizedBaseCurrency =
            baseCurrencyCode.Trim().ToUpperInvariant();

        // ====================================
        // VALIDATE BASE CURRENCY
        // ====================================

        var baseCurrency =
            await _currencyRepository.GetByCodeAsync(
                normalizedBaseCurrency);

        if (baseCurrency is null)
        {
            throw new InvalidOperationException(
                $"Base currency '{normalizedBaseCurrency}' does not exist.");
        }

        if (!baseCurrency.IsActive)
        {
            throw new InvalidOperationException(
                $"Base currency '{normalizedBaseCurrency}' is inactive.");
        }

        // ====================================
        // RETRIEVE PROVIDER RATES
        // ====================================

        var providerRates =
            await _exchangeRateProvider.GetRatesAsync(
                normalizedBaseCurrency,
                cancellationToken);

        if (providerRates is null ||
            providerRates.Count == 0)
        {
            throw new InvalidOperationException(
                $"Exchange rate provider '{_exchangeRateProvider.Name}' returned no rates.");
        }

        var synchronizedRates =
            new List<ExchangeRate>();

        // ====================================
        // VALIDATE AND PREPARE RATES
        // ====================================

        foreach (var providerRate in providerRates)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ValidateProviderRate(
                providerRate,
                normalizedBaseCurrency);

            var quoteCurrencyCode =
                providerRate.QuoteCurrencyCode
                    .Trim()
                    .ToUpperInvariant();

            var quoteCurrency =
                await _currencyRepository.GetByCodeAsync(
                    quoteCurrencyCode);

            if (quoteCurrency is null)
            {
                throw new InvalidOperationException(
                    $"Quote currency '{quoteCurrencyCode}' does not exist.");
            }

            if (!quoteCurrency.IsActive)
            {
                throw new InvalidOperationException(
                    $"Quote currency '{quoteCurrencyCode}' is inactive.");
            }

            var exchangeRate =
                new ExchangeRate
                {
                    BaseCurrencyCode =
                        normalizedBaseCurrency,

                    QuoteCurrencyCode =
                        quoteCurrencyCode,

                    Rate =
                        providerRate.Rate,

                    Source =
                        providerRate.Source.Trim(),

                    EffectiveAt =
                        providerRate.EffectiveAt,

                    RetrievedAt =
                        DateTime.Now,

                    IsActive =
                        true
                };

            synchronizedRates.Add(exchangeRate);
        }

        // ====================================
        // PERSIST SYNCHRONIZED RATES
        // ====================================

        foreach (var exchangeRate in synchronizedRates)
        {
            await _exchangeRateRepository.AddAsync(
                exchangeRate);
        }

        await _exchangeRateRepository.SaveChangesAsync();

        return synchronizedRates;
    }

    // ====================================
    // VALIDATE PROVIDER RATE
    // ====================================

    private static void ValidateProviderRate(
        ExchangeRateData providerRate,
        string expectedBaseCurrencyCode)
    {
        if (providerRate is null)
        {
            throw new InvalidOperationException(
                "Exchange rate provider returned a null rate.");
        }

        if (string.IsNullOrWhiteSpace(
                providerRate.BaseCurrencyCode))
        {
            throw new InvalidOperationException(
                "Exchange rate provider returned an empty base currency code.");
        }

        var returnedBaseCurrency =
            providerRate.BaseCurrencyCode
                .Trim()
                .ToUpperInvariant();

        if (returnedBaseCurrency != expectedBaseCurrencyCode)
        {
            throw new InvalidOperationException(
                $"Exchange rate provider returned unexpected base currency '{providerRate.BaseCurrencyCode}'.");
        }

        if (string.IsNullOrWhiteSpace(
                providerRate.QuoteCurrencyCode))
        {
            throw new InvalidOperationException(
                "Exchange rate provider returned an empty quote currency code.");
        }

        if (providerRate.Rate <= 0)
        {
            throw new InvalidOperationException(
                $"Exchange rate provider returned an invalid rate for '{providerRate.BaseCurrencyCode}/{providerRate.QuoteCurrencyCode}'.");
        }

        if (string.IsNullOrWhiteSpace(
                providerRate.Source))
        {
            throw new InvalidOperationException(
                "Exchange rate provider returned an empty source.");
        }

        if (providerRate.EffectiveAt == default)
        {
            throw new InvalidOperationException(
                "Exchange rate provider returned an invalid effective time.");
        }
    }
}
