namespace backend.Application.Currencies.Models;

public class ExchangeRateData
{
    // ====================================
    // CURRENCY PAIR
    // ====================================

    public string BaseCurrencyCode { get; init; } = string.Empty;

    public string QuoteCurrencyCode { get; init; } = string.Empty;

    // ====================================
    // RATE
    // ====================================

    public decimal Rate { get; init; }

    // ====================================
    // SOURCE
    // ====================================

    public string Source { get; init; } = string.Empty;

    // ====================================
    // RATE TIMING
    // ====================================

    public DateTime EffectiveAt { get; init; }
}