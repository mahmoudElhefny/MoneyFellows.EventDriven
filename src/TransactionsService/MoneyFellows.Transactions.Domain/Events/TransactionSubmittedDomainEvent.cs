using MoneyFellows.Shared.Kernel;

namespace MoneyFellows.Transactions.Domain.Events;

public sealed record TransactionSubmittedDomainEvent : DomainEvent
{
    public Guid TransactionId { get; init; }
    public decimal TotalAmount { get; init; }
    public string Currency { get; init; } = "EGP";
}
