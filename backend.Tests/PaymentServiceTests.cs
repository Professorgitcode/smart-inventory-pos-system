using backend.Application.Payments.Abstractions;
using backend.Domain.Entities;
using backend.Domain.Enums;
using backend.DTOs;
using Moq;

namespace backend.Tests;

public class PaymentServiceTests
{
    private readonly Mock<IPaymentRepository> _paymentRepository;
    private readonly PaymentService _paymentService;

    public PaymentServiceTests()
    {
        _paymentRepository = new Mock<IPaymentRepository>();
        _paymentService = new PaymentService(_paymentRepository.Object);
    }

    private static CreatePaymentDto CreateValidDto(
        int orderId = 1,
        PaymentMethod method = PaymentMethod.Cash,
        string currencyCode = "USD",
        decimal amountReceived = 100m)
    {
        return new CreatePaymentDto
        {
            OrderId = orderId,
            Method = method,
            CurrencyCode = currencyCode,
            AmountReceived = amountReceived
        };
    }

    private static Order CreatePendingOrder(
        int id = 1,
        decimal totalAmount = 100m,
        string currencyCode = "USD")
    {
        return new Order
        {
            Id = id,
            Status = OrderStatus.Pending,
            CurrencyCode = currencyCode,
            TotalAmount = totalAmount,
            CustomerName = "Test Customer",
            CustomerPhone = "0771234567"
        };
    }

    // ====================================
    // VALIDATION TESTS
    // ====================================

    [Fact]
    public async Task CreatePaymentAsync_NullRequest_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _paymentService.CreatePaymentAsync(null!));
    }

    [Fact]
    public async Task CreatePaymentAsync_InvalidOrderId_ThrowsArgumentException()
    {
        var dto = CreateValidDto(orderId: 0);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _paymentService.CreatePaymentAsync(dto));
    }

    [Fact]
    public async Task CreatePaymentAsync_InvalidAmount_ThrowsArgumentException()
    {
        var dto = CreateValidDto(amountReceived: 0m);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _paymentService.CreatePaymentAsync(dto));
    }

    [Fact]
    public async Task CreatePaymentAsync_MissingCurrency_ThrowsArgumentException()
    {
        var dto = CreateValidDto(currencyCode: " ");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _paymentService.CreatePaymentAsync(dto));
    }

    [Fact]
    public async Task CreatePaymentAsync_InvalidCurrencyLength_ThrowsArgumentException()
    {
        var dto = CreateValidDto(currencyCode: "US");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _paymentService.CreatePaymentAsync(dto));
    }

    [Fact]
    public async Task CreatePaymentAsync_OrderNotFound_ThrowsInvalidOperationException()
    {
        var dto = CreateValidDto();

        _paymentRepository
            .Setup(repository => repository.GetOrderByIdAsync(dto.OrderId))
            .ReturnsAsync((Order?)null);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _paymentService.CreatePaymentAsync(dto));
    }

    [Fact]
    public async Task CreatePaymentAsync_NonPendingOrder_ThrowsInvalidOperationException()
    {
        var dto = CreateValidDto();
        var order = CreatePendingOrder();
        order.Status = OrderStatus.Paid;

        _paymentRepository
            .Setup(repository => repository.GetOrderByIdAsync(dto.OrderId))
            .ReturnsAsync(order);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _paymentService.CreatePaymentAsync(dto));
    }

    [Fact]
    public async Task CreatePaymentAsync_CurrencyMismatch_ThrowsInvalidOperationException()
    {
        var dto = CreateValidDto(currencyCode: "USD");
        var order = CreatePendingOrder(currencyCode: "ZWG");

        _paymentRepository
            .Setup(repository => repository.GetOrderByIdAsync(dto.OrderId))
            .ReturnsAsync(order);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _paymentService.CreatePaymentAsync(dto));
    }

    // ====================================
    // SUCCESSFUL PAYMENT CREATION TESTS
    // ====================================

    [Fact]
    public async Task CreatePaymentAsync_ValidCashPayment_CreatesPaymentForCorrectOrder()
    {
        var dto = CreateValidDto(orderId: 7, amountReceived: 120m);
        var order = CreatePendingOrder(id: 7, totalAmount: 100m);

        _paymentRepository
            .Setup(repository => repository.GetOrderByIdAsync(7))
            .ReturnsAsync(order);

        var result = await _paymentService.CreatePaymentAsync(dto);

        Assert.Equal(7, result.OrderId);
        Assert.Equal(PaymentMethod.Cash, result.Method);
        Assert.Equal(PaymentProvider.Internal, result.Provider);
        Assert.Equal(PaymentStatus.Pending, result.Status);
    }

    [Fact]
    public async Task CreatePaymentAsync_ValidPayment_UsesAuthoritativeOrderTotal()
    {
        var dto = CreateValidDto(amountReceived: 250m);
        var order = CreatePendingOrder(totalAmount: 200m);

        _paymentRepository
            .Setup(repository => repository.GetOrderByIdAsync(1))
            .ReturnsAsync(order);

        var result = await _paymentService.CreatePaymentAsync(dto);

        Assert.Equal(200m, result.AmountDue);
    }

    [Fact]
    public async Task CreatePaymentAsync_CashPayment_CalculatesCashChange()
    {
        var dto = CreateValidDto(amountReceived: 250m);
        var order = CreatePendingOrder(totalAmount: 200m);

        _paymentRepository
            .Setup(repository => repository.GetOrderByIdAsync(1))
            .ReturnsAsync(order);

        var result = await _paymentService.CreatePaymentAsync(dto);

        Assert.Equal(50m, result.ChangeAmount);
    }

    [Fact]
    public async Task CreatePaymentAsync_LowercaseCurrency_NormalizesCurrencyCode()
    {
        var dto = CreateValidDto(currencyCode: "usd");
        var order = CreatePendingOrder(currencyCode: "USD");

        _paymentRepository
            .Setup(repository => repository.GetOrderByIdAsync(1))
            .ReturnsAsync(order);

        var result = await _paymentService.CreatePaymentAsync(dto);

        Assert.Equal("USD", result.CurrencyCode);
    }

    [Fact]
    public async Task CreatePaymentAsync_ValidPayment_GeneratesMerchantReference()
    {
        var dto = CreateValidDto();
        var order = CreatePendingOrder();

        _paymentRepository
            .Setup(repository => repository.GetOrderByIdAsync(1))
            .ReturnsAsync(order);

        var result = await _paymentService.CreatePaymentAsync(dto);

        Assert.False(string.IsNullOrWhiteSpace(result.MerchantReference));
        Assert.StartsWith("PAY-", result.MerchantReference);
    }

    [Fact]
    public async Task CreatePaymentAsync_ValidPayment_SetsInitiationTimestamp()
    {
        var dto = CreateValidDto();
        var order = CreatePendingOrder();
        var before = DateTime.Now;

        _paymentRepository
            .Setup(repository => repository.GetOrderByIdAsync(1))
            .ReturnsAsync(order);

        var result = await _paymentService.CreatePaymentAsync(dto);
        var after = DateTime.Now;

        Assert.InRange(result.InitiatedAt, before, after);
    }

    [Fact]
    public async Task CreatePaymentAsync_ValidPayment_SavesPayment()
    {
        var dto = CreateValidDto();
        var order = CreatePendingOrder();

        _paymentRepository
            .Setup(repository => repository.GetOrderByIdAsync(1))
            .ReturnsAsync(order);

        await _paymentService.CreatePaymentAsync(dto);

        _paymentRepository.Verify(
            repository => repository.AddAsync(It.IsAny<Payment>()),
            Times.Once);

        _paymentRepository.Verify(
            repository => repository.SaveChangesAsync(),
            Times.Once);
    }
}
