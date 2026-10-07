using backend.Domain.Enums;

namespace backend.Application.Payments.Abstractions;

public interface IPaymentGatewayResolver
{
    IPaymentGateway Resolve(PaymentMethod method);
}