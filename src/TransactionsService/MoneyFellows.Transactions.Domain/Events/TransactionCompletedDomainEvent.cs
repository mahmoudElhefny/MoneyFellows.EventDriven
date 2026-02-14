using MoneyFellows.Shared.Kernel;

namespace MoneyFellows.Transactions.Domain.Events;

public sealed record TransactionCompletedDomainEvent : DomainEvent
{
    public Guid TransactionId { get; init; }
}
