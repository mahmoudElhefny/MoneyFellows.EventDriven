namespace MoneyFellows.Shared.Kernel;

public abstract record DomainEvent : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime OccurredOn { get; } = DateTime.UtcNow;
    public string CorrelationId { get; init; } = string.Empty;
}
