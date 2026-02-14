namespace MoneyFellows.Shared.Contracts.IntegrationEvents;

public record PaymentFailedIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredOn { get; init; } = DateTime.UtcNow;
    public string CorrelationId { get; init; } = string.Empty;
    public Guid PaymentId { get; init; }
    public Guid TransactionId { get; init; }
    public string Reason { get; init; } = string.Empty;
}
