using backend.Domain.Enums;

namespace backend.Application.Payments.Abstractions;

public class PaymentGatewayResult
{
    public bool Success { get; init; }

    public PaymentStatus Status { get; init; }

    public string? ProviderTransactionId { get; init; }

    public string? FailureReason { get; init; }

    public string? RedirectUrl { get; init; }

    public string? PollUrl { get; init; }
}