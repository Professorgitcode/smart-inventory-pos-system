using backend.Application.Payments.Abstractions;
using backend.Domain.Entities;
using backend.Domain.Enums;

namespace backend.Infrastructure.Payments.Gateways;

public class CashGateway : IPaymentGateway
{
    // ====================================
    // PROVIDER
    // ====================================

    public PaymentProvider Provider =>
        PaymentProvider.Internal;

    // ====================================
    // INITIATE CASH PAYMENT
    // ====================================

    public Task<PaymentGatewayResult> InitiatePaymentAsync(
        Payment payment)
    {
        if (payment == null)
        {
            return Task.FromResult(
                new PaymentGatewayResult
                {
                    Success = false,
                    Status = PaymentStatus.Failed,
                    FailureReason = "Payment is required."
                }
            );
        }

        if (payment.Method != PaymentMethod.Cash)
        {
            return Task.FromResult(
                new PaymentGatewayResult
                {
                    Success = false,
                    Status = PaymentStatus.Failed,
                    FailureReason =
                        "CashGateway can only process cash payments."
                }
            );
        }

        if (payment.AmountReceived < payment.AmountDue)
        {
            return Task.FromResult(
                new PaymentGatewayResult
                {
                    Success = false,
                    Status = PaymentStatus.Failed,
                    FailureReason =
                        "Cash received is less than the amount due."
                }
            );
        }

        return Task.FromResult(
            new PaymentGatewayResult
            {
                Success = true,
                Status = PaymentStatus.Succeeded
            }
        );
    }

    // ====================================
    // CHECK CASH PAYMENT STATUS
    // ====================================

    public Task<PaymentGatewayResult> CheckStatusAsync(
        Payment payment)
    {
        if (payment == null)
        {
            return Task.FromResult(
                new PaymentGatewayResult
                {
                    Success = false,
                    Status = PaymentStatus.Failed,
                    FailureReason = "Payment is required."
                }
            );
        }

        return Task.FromResult(
            new PaymentGatewayResult
            {
                Success = payment.Status == PaymentStatus.Succeeded,
                Status = payment.Status,
                ProviderTransactionId =
                    payment.ProviderTransactionId,
                FailureReason =
                    payment.FailureReason
            }
        );
    }

    // ====================================
    // CANCEL CASH PAYMENT
    // ====================================

    public Task<bool> CancelPaymentAsync(
        Payment payment)
    {
        if (payment == null)
        {
            return Task.FromResult(false);
        }

        if (payment.Status == PaymentStatus.Succeeded)
        {
            return Task.FromResult(false);
        }

        return Task.FromResult(true);
    }
}