using backend.Domain.Enums;

namespace backend.DTOs;

public class CreatePaymentDto
{
    // ====================================
    // ORDER
    // ====================================

    public int OrderId { get; set; }

    // ====================================
    // PAYMENT METHOD
    // ====================================

    public PaymentMethod Method { get; set; }

    // ====================================
    // PAYMENT CURRENCY
    // ====================================

    public string CurrencyCode { get; set; } = "USD";

    // ====================================
    // CUSTOMER PAYMENT CONTACT
    // ====================================

    public string? CustomerPhone { get; set; }

    // ====================================
    // AMOUNT RECEIVED
    // ====================================

    public decimal AmountReceived { get; set; }
}