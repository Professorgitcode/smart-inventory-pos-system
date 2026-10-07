using backend.Application.Payments.Abstractions;
using backend.Domain.Enums;
using backend.Infrastructure.Payments;
using backend.Infrastructure.Payments.Gateways;

namespace backend.Tests;

public class PaymentGatewayResolverTests
{
    // ====================================
    // CASH GATEWAY RESOLUTION
    // ====================================

    [Fact]
    public void Resolve_Cash_ReturnsCashGateway()
    {
        // Arrange
        var cashGateway = new CashGateway();

        var gateways = new IPaymentGateway[]
        {
            cashGateway
        };

        var resolver =
            new PaymentGatewayResolver(gateways);

        // Act
        var result =
            resolver.Resolve(PaymentMethod.Cash);

        // Assert
        Assert.Same(cashGateway, result);
    }

    // ====================================
    // PAYNOW GATEWAY RESOLUTION
    // ====================================

    [Fact]
    public void Resolve_EcoCash_ReturnsPaynowGateway()
    {
        // Arrange
        var cashGateway = new CashGateway();
        var paynowGateway = CreatePaynowGateway();

        var gateways = new IPaymentGateway[]
        {
            cashGateway,
            paynowGateway
        };

        var resolver =
            new PaymentGatewayResolver(gateways);

        // Act
        var result =
            resolver.Resolve(PaymentMethod.EcoCash);

        // Assert
        Assert.Same(paynowGateway, result);
    }

    [Fact]
    public void Resolve_OneMoney_ReturnsPaynowGateway()
    {
        // Arrange
        var paynowGateway = CreatePaynowGateway();

        var gateways = new IPaymentGateway[]
        {
            paynowGateway
        };

        var resolver =
            new PaymentGatewayResolver(gateways);

        // Act
        var result =
            resolver.Resolve(PaymentMethod.OneMoney);

        // Assert
        Assert.Same(paynowGateway, result);
    }

    [Fact]
    public void Resolve_BankCard_ReturnsPaynowGateway()
    {
        // Arrange
        var paynowGateway = CreatePaynowGateway();

        var gateways = new IPaymentGateway[]
        {
            paynowGateway
        };

        var resolver =
            new PaymentGatewayResolver(gateways);

        // Act
        var result =
            resolver.Resolve(PaymentMethod.BankCard);

        // Assert
        Assert.Same(paynowGateway, result);
    }

    [Fact]
    public void Resolve_MobileMoney_ReturnsPaynowGateway()
    {
        // Arrange
        var paynowGateway = CreatePaynowGateway();

        var gateways = new IPaymentGateway[]
        {
            paynowGateway
        };

        var resolver =
            new PaymentGatewayResolver(gateways);

        // Act
        var result =
            resolver.Resolve(PaymentMethod.MobileMoney);

        // Assert
        Assert.Same(paynowGateway, result);
    }

    // ====================================
    // UNSUPPORTED PAYMENT METHOD
    // ====================================

    [Fact]
    public void Resolve_Other_ThrowsException()
    {
        // Arrange
        var cashGateway = new CashGateway();

        var gateways = new IPaymentGateway[]
        {
            cashGateway
        };

        var resolver =
            new PaymentGatewayResolver(gateways);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(
            () => resolver.Resolve(PaymentMethod.Other)
        );
    }

    // ====================================
    // MISSING REGISTERED GATEWAY
    // ====================================

    [Fact]
    public void Resolve_Cash_WhenGatewayIsNotRegistered_ThrowsException()
    {
        // Arrange
        var gateways =
            Array.Empty<IPaymentGateway>();

        var resolver =
            new PaymentGatewayResolver(gateways);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(
            () => resolver.Resolve(PaymentMethod.Cash)
        );
    }

    [Fact]
    public void Resolve_EcoCash_WhenPaynowGatewayIsNotRegistered_ThrowsException()
    {
        // Arrange
        var cashGateway = new CashGateway();

        var gateways = new IPaymentGateway[]
        {
            cashGateway
        };

        var resolver =
            new PaymentGatewayResolver(gateways);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(
            () => resolver.Resolve(PaymentMethod.EcoCash)
        );
    }

    // ====================================
    // TEST HELPERS
    // ====================================

    private static PaynowGateway CreatePaynowGateway()
    {
        var options =
            Microsoft.Extensions.Options.Options.Create(
                new backend.Application.Payments.Configuration.PaynowOptions()
            );

        return new PaynowGateway(options);
    }
}