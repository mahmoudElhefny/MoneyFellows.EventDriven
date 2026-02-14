using MoneyFellows.Shared.Kernel;

namespace MoneyFellows.Transactions.Domain.Events;

public sealed record TransactionCreatedDomainEvent : DomainEvent
{
    public Guid TransactionId { get; init; }
}
