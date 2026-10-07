using backend.Application.Payments.Abstractions;
using backend.Application.Payments.Configuration;
using backend.Domain.Entities;
using backend.Domain.Enums;
using Microsoft.Extensions.Options;

namespace backend.Infrastructure.Payments.Gateways;

public class PaynowGateway : IPaymentGateway
{
    private readonly PaynowOptions _options;

    public PaynowGateway(
        IOptions<PaynowOptions> options)
    {
        _options = options.Value;
    }

    // ====================================
    // PROVIDER
    // ====================================

    public PaymentProvider Provider =>
        PaymentProvider.Paynow;

    // ====================================
    // INITIATE PAYNOW PAYMENT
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

        if (payment.Method == PaymentMethod.Cash)
        {
            return Task.FromResult(
                new PaymentGatewayResult
                {
                    Success = false,
                    Status = PaymentStatus.Failed,
                    FailureReason =
                        "PaynowGateway cannot process cash payments."
                }
            );
        }

        if (!IsConfigured())
        {
            return Task.FromResult(
                new PaymentGatewayResult
                {
                    Success = false,
                    Status = PaymentStatus.Failed,
                    FailureReason =
                        "Paynow payment gateway is not fully configured."
                }
            );
        }

        // ====================================
        // REAL PAYNOW INTEGRATION
        // ====================================
        //
        // The actual Paynow HTTP integration will be
        // implemented after valid Paynow credentials
        // and sandbox configuration are available.
        //
        // We deliberately do not fabricate a provider
        // transaction ID, redirect URL, or successful
        // payment response here.
        //

        return Task.FromResult(
            new PaymentGatewayResult
            {
                Success = false,
                Status = PaymentStatus.Failed,
                FailureReason =
                    "Paynow integration is not yet connected to the provider API."
            }
        );
    }

    // ====================================
    // CHECK PAYNOW PAYMENT STATUS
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

        if (string.IsNullOrWhiteSpace(
                payment.ProviderTransactionId))
        {
            return Task.FromResult(
                new PaymentGatewayResult
                {
                    Success = false,
                    Status = PaymentStatus.Failed,
                    FailureReason =
                        "Paynow provider transaction ID is required."
                }
            );
        }

        // ====================================
        // REAL PAYNOW STATUS CHECK
        // ====================================
        //
        // This will be implemented when the actual
        // Paynow API integration is connected.
        //

        return Task.FromResult(
            new PaymentGatewayResult
            {
                Success = false,
                Status = PaymentStatus.Failed,
                ProviderTransactionId =
                    payment.ProviderTransactionId,
                FailureReason =
                    "Paynow status verification is not yet connected to the provider API."
            }
        );
    }

    // ====================================
    // CANCEL PAYNOW PAYMENT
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

        // ====================================
        // REAL PAYNOW CANCELLATION
        // ====================================
        //
        // Paynow-specific cancellation behavior will
        // be implemented once the provider API lifecycle
        // is connected.
        //

        return Task.FromResult(false);
    }

    // ====================================
    // CONFIGURATION VALIDATION
    // ====================================

    private bool IsConfigured()
    {
        return
            !string.IsNullOrWhiteSpace(_options.IntegrationId)
            &&
            !string.IsNullOrWhiteSpace(_options.IntegrationKey)
            &&
            !string.IsNullOrWhiteSpace(_options.BaseUrl)
            &&
            !string.IsNullOrWhiteSpace(_options.ReturnUrl)
            &&
            !string.IsNullOrWhiteSpace(_options.ResultUrl);
    }
}
