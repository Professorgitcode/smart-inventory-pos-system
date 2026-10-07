using backend.Application.Payments.Configuration;
using backend.Domain.Entities;
using backend.Domain.Enums;
using backend.Infrastructure.Payments.Gateways;
using Microsoft.Extensions.Options;

namespace backend.Tests;

public class PaynowGatewayTests
{
    private readonly PaynowGateway _paynowGateway;

    public PaynowGatewayTests()
    {
        var options = Options.Create(
            new PaynowOptions());

        _paynowGateway = new PaynowGateway(options);
    }

    private static Payment CreatePayment(
        PaymentMethod method = PaymentMethod.MobileMoney,
        PaymentStatus status = PaymentStatus.Pending)
    {
        return new Payment
        {
            Method = method,
            Provider = PaymentProvider.Paynow,
            Status = status,
            AmountDue = 100m,
            AmountReceived = 100m,
            CurrencyCode = "USD",
            MerchantReference = "PAY-TEST"
        };
    }

    // ====================================
    // PROVIDER TESTS
    // ====================================

    [Fact]
    public void Provider_ReturnsPaynow()
    {
        Assert.Equal(
            PaymentProvider.Paynow,
            _paynowGateway.Provider);
    }

    // ====================================
    // INITIATION TESTS
    // ====================================

    [Fact]
    public async Task InitiatePaymentAsync_NullPayment_ReturnsFailure()
    {
        var result =
            await _paynowGateway.InitiatePaymentAsync(null!);

        Assert.False(result.Success);
        Assert.Equal(
            PaymentStatus.Failed,
            result.Status);
        Assert.Equal(
            "Payment is required.",
            result.FailureReason);
    }

    [Fact]
    public async Task InitiatePaymentAsync_CashPayment_ReturnsFailure()
    {
        var payment =
            CreatePayment(
                method: PaymentMethod.Cash);

        var result =
            await _paynowGateway.InitiatePaymentAsync(payment);

        Assert.False(result.Success);
        Assert.Equal(
            PaymentStatus.Failed,
            result.Status);
        Assert.Equal(
            "PaynowGateway cannot process cash payments.",
            result.FailureReason);
    }

    [Fact]
    public async Task InitiatePaymentAsync_MissingConfiguration_ReturnsFailure()
    {
        var payment = CreatePayment();

        var result =
            await _paynowGateway.InitiatePaymentAsync(payment);

        Assert.False(result.Success);
        Assert.Equal(
            PaymentStatus.Failed,
            result.Status);
        Assert.Equal(
            "Paynow payment gateway is not fully configured.",
            result.FailureReason);
    }

    [Fact]
    public async Task InitiatePaymentAsync_CompleteConfiguration_ReturnsNotConnectedFailure()
    {
        var options = Options.Create(
            new PaynowOptions
            {
                IntegrationId = "TEST-ID",
                IntegrationKey = "TEST-KEY",
                BaseUrl = "https://example.test",
                ReturnUrl = "https://example.test/return",
                ResultUrl = "https://example.test/result"
            });

        var gateway =
            new PaynowGateway(options);

        var payment = CreatePayment();

        var result =
            await gateway.InitiatePaymentAsync(payment);

        Assert.False(result.Success);
        Assert.Equal(
            PaymentStatus.Failed,
            result.Status);
        Assert.Equal(
            "Paynow integration is not yet connected to the provider API.",
            result.FailureReason);
        Assert.Null(result.ProviderTransactionId);
        Assert.Null(result.RedirectUrl);
        Assert.Null(result.PollUrl);
    }

    // ====================================
    // STATUS TESTS
    // ====================================

    [Fact]
    public async Task CheckStatusAsync_NullPayment_ReturnsFailure()
    {
        var result =
            await _paynowGateway.CheckStatusAsync(null!);

        Assert.False(result.Success);
        Assert.Equal(
            PaymentStatus.Failed,
            result.Status);
        Assert.Equal(
            "Payment is required.",
            result.FailureReason);
    }

    [Fact]
    public async Task CheckStatusAsync_MissingProviderReference_ReturnsFailure()
    {
        var payment = CreatePayment();

        var result =
            await _paynowGateway.CheckStatusAsync(payment);

        Assert.False(result.Success);
        Assert.Equal(
            PaymentStatus.Failed,
            result.Status);
        Assert.Equal(
            "Paynow provider transaction ID is required.",
            result.FailureReason);
    }

    [Fact]
    public async Task CheckStatusAsync_WithProviderReference_ReturnsNotConnectedFailure()
    {
        var payment = CreatePayment();

        payment.ProviderTransactionId =
            "PAYNOW-TEST-001";

        var result =
            await _paynowGateway.CheckStatusAsync(payment);

        Assert.False(result.Success);
        Assert.Equal(
            PaymentStatus.Failed,
            result.Status);
        Assert.Equal(
            "PAYNOW-TEST-001",
            result.ProviderTransactionId);
        Assert.Equal(
            "Paynow status verification is not yet connected to the provider API.",
            result.FailureReason);
    }

    // ====================================
    // CANCELLATION TESTS
    // ====================================

    [Fact]
    public async Task CancelPaymentAsync_NullPayment_ReturnsFalse()
    {
        var result =
            await _paynowGateway.CancelPaymentAsync(null!);

        Assert.False(result);
    }

    [Fact]
    public async Task CancelPaymentAsync_SucceededPayment_ReturnsFalse()
    {
        var payment =
            CreatePayment(
                status: PaymentStatus.Succeeded);

        var result =
            await _paynowGateway.CancelPaymentAsync(payment);

        Assert.False(result);
    }

    [Fact]
    public async Task CancelPaymentAsync_PendingPayment_ReturnsFalse()
    {
        var payment =
            CreatePayment(
                status: PaymentStatus.Pending);

        var result =
            await _paynowGateway.CancelPaymentAsync(payment);

        Assert.False(result);
    }
}
