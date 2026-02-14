using MoneyFellows.Shared.Kernel;

namespace MoneyFellows.Payments.Domain.Events;

public sealed record PaymentFailedDomainEvent : DomainEvent
{
    public Guid PaymentId { get; init; }
    public Guid TransactionId { get; init; }
    public string Reason { get; init; } = string.Empty;
}
