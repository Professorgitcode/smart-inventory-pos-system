using backend.Domain.Entities;
using backend.Domain.Enums;
using backend.Infrastructure.Payments.Gateways;

namespace backend.Tests;

public class CashGatewayTests
{
    private readonly CashGateway _cashGateway;

    public CashGatewayTests()
    {
        _cashGateway = new CashGateway();
    }

    private static Payment CreateCashPayment(
        decimal amountDue = 100m,
        decimal amountReceived = 100m,
        PaymentStatus status = PaymentStatus.Pending)
    {
        return new Payment
        {
            Method = PaymentMethod.Cash,
            Provider = PaymentProvider.Internal,
            Status = status,
            AmountDue = amountDue,
            AmountReceived = amountReceived,
            CurrencyCode = "USD",
            MerchantReference = "PAY-TEST"
        };
    }

    // ====================================
    // PROVIDER TESTS
    // ====================================

    [Fact]
    public void Provider_ReturnsInternal()
    {
        Assert.Equal(
            PaymentProvider.Internal,
            _cashGateway.Provider);
    }

    // ====================================
    // INITIATION TESTS
    // ====================================

    [Fact]
    public async Task InitiatePaymentAsync_NullPayment_ReturnsFailure()
    {
        var result =
            await _cashGateway.InitiatePaymentAsync(null!);

        Assert.False(result.Success);
        Assert.Equal(
            PaymentStatus.Failed,
            result.Status);
        Assert.Equal(
            "Payment is required.",
            result.FailureReason);
    }

    [Fact]
    public async Task InitiatePaymentAsync_NonCashPayment_ReturnsFailure()
    {
        var payment = CreateCashPayment();
        payment.Method = PaymentMethod.BankCard;

        var result =
            await _cashGateway.InitiatePaymentAsync(payment);

        Assert.False(result.Success);
        Assert.Equal(
            PaymentStatus.Failed,
            result.Status);
        Assert.Equal(
            "CashGateway can only process cash payments.",
            result.FailureReason);
    }

    [Fact]
    public async Task InitiatePaymentAsync_InsufficientCash_ReturnsFailure()
    {
        var payment = CreateCashPayment(
            amountDue: 100m,
            amountReceived: 50m);

        var result =
            await _cashGateway.InitiatePaymentAsync(payment);

        Assert.False(result.Success);
        Assert.Equal(
            PaymentStatus.Failed,
            result.Status);
        Assert.Equal(
            "Cash received is less than the amount due.",
            result.FailureReason);
    }

    [Fact]
    public async Task InitiatePaymentAsync_ExactCash_ReturnsSucceeded()
    {
        var payment = CreateCashPayment(
            amountDue: 100m,
            amountReceived: 100m);

        var result =
            await _cashGateway.InitiatePaymentAsync(payment);

        Assert.True(result.Success);
        Assert.Equal(
            PaymentStatus.Succeeded,
            result.Status);
        Assert.Null(result.ProviderTransactionId);
        Assert.Null(result.FailureReason);
    }

    [Fact]
    public async Task InitiatePaymentAsync_ExcessCash_ReturnsSucceeded()
    {
        var payment = CreateCashPayment(
            amountDue: 100m,
            amountReceived: 150m);

        var result =
            await _cashGateway.InitiatePaymentAsync(payment);

        Assert.True(result.Success);
        Assert.Equal(
            PaymentStatus.Succeeded,
            result.Status);
    }

    // ====================================
    // STATUS TESTS
    // ====================================

    [Fact]
    public async Task CheckStatusAsync_NullPayment_ReturnsFailure()
    {
        var result =
            await _cashGateway.CheckStatusAsync(null!);

        Assert.False(result.Success);
        Assert.Equal(
            PaymentStatus.Failed,
            result.Status);
        Assert.Equal(
            "Payment is required.",
            result.FailureReason);
    }

    [Fact]
    public async Task CheckStatusAsync_PendingPayment_ReturnsPending()
    {
        var payment =
            CreateCashPayment(status: PaymentStatus.Pending);

        var result =
            await _cashGateway.CheckStatusAsync(payment);

        Assert.False(result.Success);
        Assert.Equal(
            PaymentStatus.Pending,
            result.Status);
    }

    [Fact]
    public async Task CheckStatusAsync_SucceededPayment_ReturnsSucceeded()
    {
        var payment =
            CreateCashPayment(
                status: PaymentStatus.Succeeded);

        var result =
            await _cashGateway.CheckStatusAsync(payment);

        Assert.True(result.Success);
        Assert.Equal(
            PaymentStatus.Succeeded,
            result.Status);
    }

    [Fact]
    public async Task CheckStatusAsync_PreservesProviderReference()
    {
        var payment =
            CreateCashPayment(
                status: PaymentStatus.Succeeded);

        payment.ProviderTransactionId = "CASH-001";

        var result =
            await _cashGateway.CheckStatusAsync(payment);

        Assert.Equal(
            "CASH-001",
            result.ProviderTransactionId);
    }

    // ====================================
    // CANCELLATION TESTS
    // ====================================

    [Fact]
    public async Task CancelPaymentAsync_NullPayment_ReturnsFalse()
    {
        var result =
            await _cashGateway.CancelPaymentAsync(null!);

        Assert.False(result);
    }

    [Fact]
    public async Task CancelPaymentAsync_SucceededPayment_ReturnsFalse()
    {
        var payment =
            CreateCashPayment(
                status: PaymentStatus.Succeeded);

        var result =
            await _cashGateway.CancelPaymentAsync(payment);

        Assert.False(result);
    }

    [Fact]
    public async Task CancelPaymentAsync_PendingPayment_ReturnsTrue()
    {
        var payment =
            CreateCashPayment(
                status: PaymentStatus.Pending);

        var result =
            await _cashGateway.CancelPaymentAsync(payment);

        Assert.True(result);
    }
}
