using MoneyFellows.Shared.Kernel;

namespace MoneyFellows.Payments.Domain.Events;

public sealed record PaymentCreatedDomainEvent : DomainEvent
{
    public Guid PaymentId { get; init; }
    public Guid TransactionId { get; init; }
    public decimal Amount { get; init; }
}
