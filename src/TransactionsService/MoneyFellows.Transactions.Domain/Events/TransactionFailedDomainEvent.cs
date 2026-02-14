using MoneyFellows.Shared.Kernel;

namespace MoneyFellows.Transactions.Domain.Events;

public sealed record TransactionFailedDomainEvent : DomainEvent
{
    public Guid TransactionId { get; init; }
    public string Reason { get; init; } = string.Empty;
}
