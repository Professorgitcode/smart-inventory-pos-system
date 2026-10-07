namespace backend.Domain.Entities;

public class ExchangeRate
{
    public int Id { get; set; }

    // ====================================
    // SOURCE CURRENCY
    // ====================================

    public string BaseCurrencyCode { get; set; } = string.Empty;

    // ====================================
    // TARGET CURRENCY
    // ====================================

    public string QuoteCurrencyCode { get; set; } = string.Empty;

    // ====================================
    // EXCHANGE RATE
    // ====================================

    public decimal Rate { get; set; }

    // ====================================
    // RATE SOURCE
    // ====================================

    public string Source { get; set; } = string.Empty;

    // ====================================
    // RATE TIMING
    // ====================================

    public DateTime EffectiveAt { get; set; }

    public DateTime RetrievedAt { get; set; }

    // ====================================
    // RATE STATUS
    // ====================================

    public bool IsActive { get; set; } = true;
}