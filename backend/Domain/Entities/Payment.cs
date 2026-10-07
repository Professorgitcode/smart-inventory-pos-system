using backend.Domain.Enums;
namespace backend.Domain.Entities;

public class Payment
{
    // ====================================
    // PRIMARY KEY
    // ====================================

    public int Id { get; set; }

    // ====================================
    // ORDER RELATIONSHIP
    // ====================================

    public int OrderId { get; set; }

    public Order Order { get; set; } = null!;

    // ====================================
    // PROVIDER / METHOD
    // ====================================

    public PaymentProvider Provider { get; set; }

    public PaymentMethod Method { get; set; }

    // ====================================
    // PAYMENT STATUS
    // ====================================

    public PaymentStatus Status { get; set; } =
        PaymentStatus.Pending;

    // ====================================
    // SETTLEMENT CURRENCY
    // ====================================

    // Currency actually used to settle the payment.
    //
    // This can differ from Order.CurrencyCode.
    //
    // Example:
    //
    // Order currency   = USD
    // Payment currency = ZWG
    // ====================================

    public string CurrencyCode { get; set; } =
        "USD";

    // ====================================
    // PAYMENT AMOUNTS
    // ====================================

    // Amount due in the payment currency.
    public decimal AmountDue { get; set; }

    // Amount actually received/charged.
    public decimal AmountReceived { get; set; }

    // Applicable mainly to cash payments.
    public decimal ChangeAmount { get; set; }

    // ====================================
    // EXCHANGE RATE SNAPSHOT
    // ====================================

    // Number of payment-currency units for
    // one order-currency unit.
    //
    // Example:
    //
    // Order currency   = USD
    // Payment currency = ZWG
    // ExchangeRate     = 26.6294
    //
    // USD 100 -> ZWG 2,662.94
    // ====================================

    public decimal? ExchangeRate { get; set; }

    public string? RateSource { get; set; }

    public DateTime? RateEffectiveAt { get; set; }

    public DateTime? RateRetrievedAt { get; set; }

    // ====================================
    // CUSTOMER PAYMENT CONTACT
    // ====================================

    public string? CustomerPhone { get; set; }

    // ====================================
    // PROVIDER REFERENCES
    // ====================================

    // Our own unique payment reference.
    public string MerchantReference { get; set; } =
        string.Empty;

    // Reference assigned by EcoCash,
    // Paynow, OneMoney, bank, etc.
    public string? ProviderTransactionId { get; set; }

    public string? RedirectUrl { get; set; }

    public string? PollUrl { get; set; }

    // ====================================
    // TIMESTAMPS
    // ====================================

    public DateTime InitiatedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    // ====================================
    // FAILURE INFORMATION
    // ====================================

    public string? FailureReason { get; set; }
}
