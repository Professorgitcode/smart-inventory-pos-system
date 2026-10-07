using backend.Application.Currencies.Abstractions;
using backend.Domain.Entities;

namespace backend.Services;

public class ExchangeRateService : IExchangeRateService
{
    private readonly ICurrencyRepository _currencyRepository;
    private readonly IExchangeRateRepository _exchangeRateRepository;

    public ExchangeRateService(
        ICurrencyRepository currencyRepository,
        IExchangeRateRepository exchangeRateRepository)
    {
        _currencyRepository = currencyRepository;
        _exchangeRateRepository = exchangeRateRepository;
    }

    // ====================================
    // GET LATEST RATE
    // ====================================

    public async Task<ExchangeRate?> GetLatestRateAsync(
        string baseCurrencyCode,
        string quoteCurrencyCode)
    {
        ValidateCurrencyCodes(
            baseCurrencyCode,
            quoteCurrencyCode
        );

        await ValidateCurrencyPairAsync(
            baseCurrencyCode,
            quoteCurrencyCode
        );

        return await _exchangeRateRepository.GetLatestAsync(
            baseCurrencyCode,
            quoteCurrencyCode
        );
    }

    // ====================================
    // GET RATE HISTORY
    // ====================================

    public async Task<List<ExchangeRate>> GetRateHistoryAsync(
        string baseCurrencyCode,
        string quoteCurrencyCode)
    {
        ValidateCurrencyCodes(
            baseCurrencyCode,
            quoteCurrencyCode
        );

        await ValidateCurrencyPairAsync(
            baseCurrencyCode,
            quoteCurrencyCode
        );

        return await _exchangeRateRepository.GetHistoryAsync(
            baseCurrencyCode,
            quoteCurrencyCode
        );
    }

    // ====================================
    // ADD EXCHANGE RATE
    // ====================================

    public async Task<ExchangeRate> AddRateAsync(
        string baseCurrencyCode,
        string quoteCurrencyCode,
        decimal rate,
        string source,
        DateTime effectiveAt)
    {
        ValidateCurrencyCodes(
            baseCurrencyCode,
            quoteCurrencyCode
        );

        await ValidateCurrencyPairAsync(
            baseCurrencyCode,
            quoteCurrencyCode
        );

        if (rate <= 0)
        {
            throw new ArgumentException(
                "Exchange rate must be greater than zero.",
                nameof(rate)
            );
        }

        if (string.IsNullOrWhiteSpace(source))
        {
            throw new ArgumentException(
                "Exchange rate source is required.",
                nameof(source)
            );
        }

        var exchangeRate = new ExchangeRate
        {
            BaseCurrencyCode = baseCurrencyCode,
            QuoteCurrencyCode = quoteCurrencyCode,
            Rate = rate,
            Source = source.Trim(),
            EffectiveAt = effectiveAt,
            RetrievedAt = DateTime.Now,
            IsActive = true
        };

        await _exchangeRateRepository.AddAsync(exchangeRate);
        await _exchangeRateRepository.SaveChangesAsync();

        return exchangeRate;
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

        if (baseCurrencyCode.Length != 3)
        {
            throw new ArgumentException(
                "Base currency code must contain exactly 3 characters.",
                nameof(baseCurrencyCode)
            );
        }

        if (quoteCurrencyCode.Length != 3)
        {
            throw new ArgumentException(
                "Quote currency code must contain exactly 3 characters.",
                nameof(quoteCurrencyCode)
            );
        }

        if (string.Equals(
                baseCurrencyCode,
                quoteCurrencyCode,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "Base and quote currencies must be different."
            );
        }
    }

    // ====================================
    // VALIDATE CURRENCY PAIR
    // ====================================

    private async Task ValidateCurrencyPairAsync(
        string baseCurrencyCode,
        string quoteCurrencyCode)
    {
        var baseCurrency =
            await _currencyRepository.GetByCodeAsync(
                baseCurrencyCode
            );

        if (baseCurrency is null)
        {
            throw new InvalidOperationException(
                $"Base currency '{baseCurrencyCode}' does not exist."
            );
        }

        if (!baseCurrency.IsActive)
        {
            throw new InvalidOperationException(
                $"Base currency '{baseCurrencyCode}' is inactive."
            );
        }

        var quoteCurrency =
            await _currencyRepository.GetByCodeAsync(
                quoteCurrencyCode
            );

        if (quoteCurrency is null)
        {
            throw new InvalidOperationException(
                $"Quote currency '{quoteCurrencyCode}' does not exist."
            );
        }

        if (!quoteCurrency.IsActive)
        {
            throw new InvalidOperationException(
                $"Quote currency '{quoteCurrencyCode}' is inactive."
            );
        }
    }
}