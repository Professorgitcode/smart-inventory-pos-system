using backend.Application.Payments.Abstractions;
using backend.Application.Currencies.Abstractions;
using backend.Application.Currencies.Models;
using backend.Domain.Entities;
using backend.Domain.Enums;
using backend.DTOs;
using backend.Infrastructure.Payments;
using Moq;

namespace backend.Tests;

public class PaymentServiceTests
{
    private readonly PaymentService _paymentService;
    private readonly Mock<IPaymentRepository> _paymentRepository;
    private readonly Mock<IPaymentGateway> _paymentGateway;
    private readonly Mock<IExchangeRateResolutionService> _exchangeRateResolutionService;
    private readonly IPaymentGatewayResolver _paymentGatewayResolver;

    public PaymentServiceTests()
{
    _paymentRepository = new Mock<IPaymentRepository>();
    _paymentGateway = new Mock<IPaymentGateway>();
        _exchangeRateResolutionService =
        new Mock<IExchangeRateResolutionService>();

        _paymentGateway
        .Setup(gateway => gateway.Provider)
        .Returns(PaymentProvider.Internal);

    _paymentGateway
        .Setup(gateway =>
            gateway.InitiatePaymentAsync(It.IsAny<Payment>()))
        .ReturnsAsync(new PaymentGatewayResult
        {
            Success = true,
            Status = PaymentStatus.Succeeded
        });

    _paymentGatewayResolver =
        new PaymentGatewayResolver(
            new[] { _paymentGateway.Object }
        );

        _paymentService = new PaymentService(
        _paymentRepository.Object,
        _paymentGatewayResolver,
        _exchangeRateResolutionService.Object
    );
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
        Assert.Equal(PaymentStatus.Succeeded, result.Status);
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

        // ====================================
    // PAYMENT GATEWAY TESTS
    // ====================================

    [Fact]
    public async Task CreatePaymentAsync_ValidCashPayment_ResolvesAndInvokesGateway()
    {
        var dto = CreateValidDto(amountReceived: 120m);
        var order = CreatePendingOrder(totalAmount: 100m);

        _paymentRepository
            .Setup(repository => repository.GetOrderByIdAsync(1))
            .ReturnsAsync(order);

        _paymentGateway
            .Setup(gateway => gateway.Provider)
            .Returns(PaymentProvider.Internal);

        _paymentGateway
            .Setup(gateway =>
                gateway.InitiatePaymentAsync(It.IsAny<Payment>()))
            .ReturnsAsync(new PaymentGatewayResult
            {
                Success = true,
                Status = PaymentStatus.Succeeded
            });

        var result =
            await _paymentService.CreatePaymentAsync(dto);

        _paymentGateway.Verify(
            gateway =>
                gateway.InitiatePaymentAsync(
                    It.Is<Payment>(payment =>
                        payment.OrderId == order.Id &&
                        payment.Method == PaymentMethod.Cash &&
                        payment.AmountDue == order.TotalAmount
                    )),
            Times.Once);

        Assert.Equal(
            PaymentStatus.Succeeded,
            result.Status);
    }

        [Fact]
    public async Task CreatePaymentAsync_ProcessingGatewayResult_KeepsPaymentProcessing()
    {
        var dto = CreateValidDto();
        var order = CreatePendingOrder();

        _paymentRepository
            .Setup(repository => repository.GetOrderByIdAsync(1))
            .ReturnsAsync(order);

        _paymentGateway
            .Setup(gateway =>
                gateway.InitiatePaymentAsync(It.IsAny<Payment>()))
            .ReturnsAsync(new PaymentGatewayResult
            {
                Success = true,
                Status = PaymentStatus.Processing,
                ProviderTransactionId = "PROVIDER-123",
                RedirectUrl = "https://payment.example/checkout",
                PollUrl = "https://payment.example/status"
            });

        var result =
            await _paymentService.CreatePaymentAsync(dto);

        Assert.Equal(
            PaymentStatus.Processing,
            result.Status);

        Assert.Null(result.CompletedAt);

        Assert.Equal(
            "PROVIDER-123",
            result.ProviderTransactionId);

        Assert.Equal(
            "https://payment.example/checkout",
            result.RedirectUrl);

        Assert.Equal(
            "https://payment.example/status",
            result.PollUrl);
    }

    [Fact]
    public async Task CreatePaymentAsync_SucceededGatewayResult_SetsCompletedAt()
    {
        var dto = CreateValidDto();
        var order = CreatePendingOrder();

        _paymentRepository
            .Setup(repository => repository.GetOrderByIdAsync(1))
            .ReturnsAsync(order);

        _paymentGateway
            .Setup(gateway =>
                gateway.InitiatePaymentAsync(It.IsAny<Payment>()))
            .ReturnsAsync(new PaymentGatewayResult
            {
                Success = true,
                Status = PaymentStatus.Succeeded,
                ProviderTransactionId = "PROVIDER-456"
            });

        var result =
            await _paymentService.CreatePaymentAsync(dto);

        Assert.Equal(
            PaymentStatus.Succeeded,
            result.Status);

        Assert.NotNull(result.CompletedAt);

        Assert.Equal(
            "PROVIDER-456",
            result.ProviderTransactionId);
    }

    [Fact]
    public async Task CreatePaymentAsync_FailedGatewayResult_KeepsPaymentFailed()
    {
        var dto = CreateValidDto();
        var order = CreatePendingOrder();

        _paymentRepository
            .Setup(repository => repository.GetOrderByIdAsync(1))
            .ReturnsAsync(order);

        _paymentGateway
            .Setup(gateway =>
                gateway.InitiatePaymentAsync(It.IsAny<Payment>()))
            .ReturnsAsync(new PaymentGatewayResult
            {
                Success = false,
                Status = PaymentStatus.Failed,
                FailureReason = "Payment was declined."
            });

        var result =
            await _paymentService.CreatePaymentAsync(dto);

        Assert.Equal(
            PaymentStatus.Failed,
            result.Status);

        Assert.Null(result.CompletedAt);

        Assert.Equal(
            "Payment was declined.",
            result.FailureReason);
    }

    [Fact]
    public async Task CreatePaymentAsync_UnsupportedPaymentMethod_ThrowsBeforeSaving()
    {
        var dto = CreateValidDto(
            method: PaymentMethod.EcoCash);

        var order = CreatePendingOrder();

        _paymentRepository
            .Setup(repository => repository.GetOrderByIdAsync(1))
            .ReturnsAsync(order);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _paymentService.CreatePaymentAsync(dto));

        _paymentRepository.Verify(
            repository =>
                repository.AddAsync(It.IsAny<Payment>()),
            Times.Never);

        _paymentRepository.Verify(
            repository =>
                repository.SaveChangesAsync(),
            Times.Never);
    }

    // ====================================
    // FOREIGN CURRENCY PAYMENT
    // ====================================

    [Fact]
    public async Task CreatePaymentAsync_ShouldConvertOrderAmountAndCaptureExchangeRateSnapshot()
    {
        // Arrange
        var effectiveAt =
            new DateTime(2026, 10, 3, 10, 0, 0);

        var retrievedAt =
            new DateTime(2026, 10, 3, 10, 5, 0);

        var exchangeRate = new ExchangeRate
        {
            BaseCurrencyCode = "USD",
            QuoteCurrencyCode = "ZWG",
            Rate = 25.50m,
            Source = "TestProvider",
            EffectiveAt = effectiveAt,
            RetrievedAt = retrievedAt,
            IsActive = true
        };

        var resolution =
            new ExchangeRateResolution
            {
                Rate = exchangeRate,
                IsCached = false,
                IsFresh = true,
                Age = TimeSpan.FromMinutes(5)
            };

        var order =
            CreatePendingOrder();

        order.CurrencyCode = "USD";
        order.TotalAmount = 100.00m;

        var dto =
            CreateValidDto();

        dto.OrderId = order.Id;
        dto.CurrencyCode = "ZWG";
        dto.AmountReceived = 2550.00m;
        dto.Method = PaymentMethod.Cash;

        _paymentRepository
            .Setup(repository =>
                repository.GetOrderByIdAsync(order.Id))
            .ReturnsAsync(order);

        _exchangeRateResolutionService
            .Setup(service =>
                service.ResolveAsync(
                    "USD",
                    "ZWG",
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync(resolution);

        // Act
        var payment =
            await _paymentService.CreatePaymentAsync(dto);

        // Assert
        Assert.Equal("ZWG", payment.CurrencyCode);

        Assert.Equal(
            2550.00m,
            payment.AmountDue
        );

        Assert.Equal(
            25.50m,
            payment.ExchangeRate
        );

        Assert.Equal(
            "TestProvider",
            payment.RateSource
        );

        Assert.Equal(
            effectiveAt,
            payment.RateEffectiveAt
        );

        Assert.Equal(
            retrievedAt,
            payment.RateRetrievedAt
        );

        _exchangeRateResolutionService.Verify(
            service =>
                service.ResolveAsync(
                    "USD",
                    "ZWG",
                    It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    // ====================================
    // FOREIGN CURRENCY GATEWAY AMOUNT
    // ====================================

    [Fact]
    public async Task CreatePaymentAsync_ShouldSendConvertedAmountToGateway()
    {
        // Arrange
        var exchangeRate = new ExchangeRate
        {
            BaseCurrencyCode = "USD",
            QuoteCurrencyCode = "ZWG",
            Rate = 25.50m,
            Source = "TestProvider",
            EffectiveAt = new DateTime(2026, 10, 3, 10, 0, 0),
            RetrievedAt = new DateTime(2026, 10, 3, 10, 5, 0),
            IsActive = true
        };

        var resolution =
            new ExchangeRateResolution
            {
                Rate = exchangeRate,
                IsCached = false,
                IsFresh = true,
                Age = TimeSpan.FromMinutes(5)
            };

        var order =
            CreatePendingOrder();

        order.CurrencyCode = "USD";
        order.TotalAmount = 100.00m;

        var dto =
            CreateValidDto();

        dto.OrderId = order.Id;
        dto.CurrencyCode = "ZWG";
        dto.AmountReceived = 2550.00m;
        dto.Method = PaymentMethod.Cash;

        _paymentRepository
            .Setup(repository =>
                repository.GetOrderByIdAsync(order.Id))
            .ReturnsAsync(order);

        _exchangeRateResolutionService
            .Setup(service =>
                service.ResolveAsync(
                    "USD",
                    "ZWG",
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync(resolution);

        // Act
        await _paymentService.CreatePaymentAsync(dto);

        // Assert
        _paymentGateway.Verify(
            gateway =>
                gateway.InitiatePaymentAsync(
                    It.Is<Payment>(payment =>
                        payment.CurrencyCode == "ZWG" &&
                        payment.AmountDue == 2550.00m &&
                        payment.ExchangeRate == 25.50m &&
                        payment.RateSource == "TestProvider"
                    )),
            Times.Once
        );
    }
}
