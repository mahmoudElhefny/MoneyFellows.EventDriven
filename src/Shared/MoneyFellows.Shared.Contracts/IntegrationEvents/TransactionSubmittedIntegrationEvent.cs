namespace MoneyFellows.Shared.Contracts.IntegrationEvents;

public record TransactionSubmittedIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredOn { get; init; } = DateTime.UtcNow;
    public string CorrelationId { get; init; } = string.Empty;
    public Guid TransactionId { get; init; }
    public decimal TotalAmount { get; init; }
    public string Currency { get; init; } = "EGP";
}
