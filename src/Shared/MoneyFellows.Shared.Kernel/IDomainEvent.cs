using MediatR;

namespace MoneyFellows.Shared.Kernel;

public interface IDomainEvent : INotification
{
    Guid EventId { get; }
    DateTime OccurredOn { get; }
    string CorrelationId { get; }
}
