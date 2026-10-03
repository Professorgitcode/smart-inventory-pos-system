using System.ComponentModel.DataAnnotations;
using backend.Domain.Enums;

namespace backend.Domain.Entities;

public class Order
{
    // ====================================
    // PRIMARY KEY
    // ====================================

    public int Id { get; set; }

    // ====================================
    // ORDER LIFECYCLE
    // ====================================

    public OrderStatus Status { get; set; } =
        OrderStatus.Pending;

    // ====================================
    // TIMESTAMP
    // ====================================

    // Orders are currently recorded in the
    // server's configured business timezone.
    public DateTime CreatedAt { get; set; }

    // ====================================
    // CASHIER
    // ====================================

    public int? CashierUserId { get; set; }
    public User? CashierUser { get; set; }

    // ====================================
    // CUSTOMER SNAPSHOT
    // ====================================

    public string CustomerName { get; set; } =
        "Walk-in Customer";

    public string? CustomerPhone { get; set; }

    // ====================================
    // ORDER CURRENCY
    // ====================================

    // Currency in which the order's financial
    // totals are represented.
    //
    // Example:
    // USD
    // ZWG
    // ====================================

    public string CurrencyCode { get; set; } =
        "USD";

    // ====================================
    // FINANCIAL SNAPSHOT
    // ====================================

    public decimal SubtotalAmount { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal TotalAmount { get; set; }

    // ====================================
    // NOTES
    // ====================================

    public string? Notes { get; set; }

    // ====================================
    // NAVIGATION PROPERTIES
    // ====================================

    public List<OrderItem> Items { get; set; } =
        new();

    public List<Payment> Payments { get; set; } =
        new();
}
