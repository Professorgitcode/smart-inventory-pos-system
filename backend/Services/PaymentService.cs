using backend.Application.Payments.Abstractions;
using backend.Domain.Entities;
using backend.Domain.Enums;
using backend.DTOs;

public class PaymentService
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly IPaymentGatewayResolver _paymentGatewayResolver;
    public PaymentService(
    IPaymentRepository paymentRepository,
    IPaymentGatewayResolver paymentGatewayResolver)
    {
        _paymentRepository = paymentRepository;
        _paymentGatewayResolver = paymentGatewayResolver;
    }

    // ====================================
    // CREATE PAYMENT
    // ====================================

    public async Task<Payment> CreatePaymentAsync(
        CreatePaymentDto dto)
    {
        // ====================================
        // REQUEST VALIDATION
        // ====================================

        if (dto == null)
            throw new ArgumentException(
                "Payment request is required."
            );

        if (dto.OrderId <= 0)
            throw new ArgumentException(
                "A valid OrderId is required."
            );

        if (dto.AmountReceived <= 0)
            throw new ArgumentException(
                "Amount received must be greater than zero."
            );

        if (string.IsNullOrWhiteSpace(dto.CurrencyCode))
            throw new ArgumentException(
                "Payment currency is required."
            );

        var currencyCode =
            dto.CurrencyCode.Trim().ToUpperInvariant();

        if (currencyCode.Length != 3)
            throw new ArgumentException(
                "Payment currency must be a valid 3-letter currency code."
            );

        // ====================================
        // FIND ORDER
        // ====================================

        var order =
            await _paymentRepository.GetOrderByIdAsync(
                dto.OrderId
            );

        if (order == null)
            throw new InvalidOperationException(
                "Order could not be found."
            );

        // ====================================
        // ORDER STATUS VALIDATION
        // ====================================

        if (order.Status != OrderStatus.Pending)
            throw new InvalidOperationException(
                "Payment can only be initiated for a pending order."
            );

        // ====================================
        // CURRENCY VALIDATION
        // ====================================

        if (!string.Equals(
                currencyCode,
                order.CurrencyCode,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Payment currency must match the order currency until exchange-rate support is implemented."
            );
        }

        // ====================================
        // PAYMENT AMOUNT
        // ====================================

        var amountDue = order.TotalAmount;

        if (amountDue <= 0)
            throw new InvalidOperationException(
                "Order total must be greater than zero."
            );

        // ====================================
        // CASH PAYMENT
        // ====================================

        if (dto.Method == PaymentMethod.Cash)
        {
            if (dto.AmountReceived < amountDue)
                throw new InvalidOperationException(
                    "Cash received is less than the amount due."
                );
        }

        // ====================================
        // CREATE PAYMENT
        // ====================================

        // The payment is initially created as Pending.
        // The resolved gateway determines the actual outcome.
        var payment = new Payment
        {
            OrderId = order.Id,

            Method = dto.Method,

            Status = PaymentStatus.Pending,

            CurrencyCode = currencyCode,

            AmountDue = amountDue,

            AmountReceived = dto.AmountReceived,

            ChangeAmount =
                dto.Method == PaymentMethod.Cash
                    ? dto.AmountReceived - amountDue
                    : 0,

            CustomerPhone =
                string.IsNullOrWhiteSpace(dto.CustomerPhone)
                    ? order.CustomerPhone
                    : dto.CustomerPhone.Trim(),

            MerchantReference =
                $"PAY-{Guid.NewGuid():N}",

            InitiatedAt = DateTime.Now
        };

        // ====================================
        // RESOLVE PAYMENT GATEWAY
        // ====================================

        var gateway =
            _paymentGatewayResolver.Resolve(dto.Method);

        // The gateway is authoritative for the provider
        // and the initial payment outcome.
        payment.Provider = gateway.Provider;

        // ====================================
        // INITIATE PAYMENT THROUGH GATEWAY
        // ====================================

        var gatewayResult =
            await gateway.InitiatePaymentAsync(payment);

        // ====================================
        // APPLY GATEWAY RESULT
        // ====================================

        payment.Status = gatewayResult.Status;

        payment.ProviderTransactionId =
            gatewayResult.ProviderTransactionId;

        payment.FailureReason =
            gatewayResult.FailureReason;

        payment.RedirectUrl =
            gatewayResult.RedirectUrl;

        payment.PollUrl =
            gatewayResult.PollUrl;

        // ====================================
        // PAYMENT COMPLETION
        // ====================================

        // A payment is completed only when the gateway
        // explicitly reports the Succeeded status.
        //
        // This is important for asynchronous providers
        // such as Paynow, where successful initiation
        // does not mean the customer has paid yet.

        if (gatewayResult.Status == PaymentStatus.Succeeded)
        {
            payment.CompletedAt = DateTime.Now;
        }

        // ====================================
        // SAVE PAYMENT
        // ====================================

        await _paymentRepository.AddAsync(payment);

        await _paymentRepository.SaveChangesAsync();

        return payment;
    }
}
