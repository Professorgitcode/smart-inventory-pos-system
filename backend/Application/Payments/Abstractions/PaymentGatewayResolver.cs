using backend.Application.Payments.Abstractions;
using backend.Domain.Enums;

namespace backend.Infrastructure.Payments;

public class PaymentGatewayResolver : IPaymentGatewayResolver
{
    private readonly IEnumerable<IPaymentGateway> _paymentGateways;

    public PaymentGatewayResolver(
        IEnumerable<IPaymentGateway> paymentGateways)
    {
        _paymentGateways = paymentGateways;
    }

    public IPaymentGateway Resolve(PaymentMethod method)
    {
        var provider = method switch
        {
            PaymentMethod.Cash =>
                PaymentProvider.Internal,

            PaymentMethod.EcoCash =>
                PaymentProvider.Paynow,

            PaymentMethod.OneMoney =>
                PaymentProvider.Paynow,

            PaymentMethod.BankCard =>
                PaymentProvider.Paynow,

            PaymentMethod.MobileMoney =>
                PaymentProvider.Paynow,

            _ => throw new InvalidOperationException(
                $"No payment gateway is currently available for payment method '{method}'."
            )
        };

        var gateway = _paymentGateways.FirstOrDefault(
            gateway => gateway.Provider == provider
        );

        if (gateway == null)
        {
            throw new InvalidOperationException(
                $"No payment gateway is registered for provider '{provider}'."
            );
        }

        return gateway;
    }
}