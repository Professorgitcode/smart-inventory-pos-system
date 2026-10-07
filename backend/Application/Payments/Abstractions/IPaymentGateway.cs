using backend.Domain.Entities;
using backend.Domain.Enums;
namespace backend.Application.Payments.Abstractions;

public interface IPaymentGateway
{
    PaymentProvider Provider { get; }

    Task<PaymentGatewayResult> InitiatePaymentAsync(
        Payment payment
    );

    Task<PaymentGatewayResult> CheckStatusAsync(
        Payment payment
    );

    Task<bool> CancelPaymentAsync(
        Payment payment
    );
}