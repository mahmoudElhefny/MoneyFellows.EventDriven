using System.Text.Json;
using Microsoft.Extensions.Logging;
using MoneyFellows.Payments.Domain.Events;
using MoneyFellows.Payments.Infrastructure.Persistence;
using MoneyFellows.Payments.Infrastructure.Persistence.Outbox;
using MoneyFellows.Shared.Contracts.IntegrationEvents;
using MoneyFellows.Shared.Kernel;

namespace MoneyFellows.Payments.Infrastructure.Messaging;

public class DomainEventDispatcher
{
    private readonly PaymentsDbContext _context;
    private readonly ILogger<DomainEventDispatcher> _logger;

    public DomainEventDispatcher(PaymentsDbContext context, ILogger<DomainEventDispatcher> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task DispatchAndSaveAsync(CancellationToken cancellationToken = default)
    {
        var domainEntities = _context.ChangeTracker
            .Entries<Entity>()
            .Where(e => e.Entity.DomainEvents.Any())
            .Select(e => e.Entity)
            .ToList();

        var domainEvents = domainEntities
            .SelectMany(e => e.DomainEvents)
            .ToList();

        foreach (var entity in domainEntities)
            entity.ClearDomainEvents();

        foreach (var domainEvent in domainEvents)
        {
            var integrationEvent = MapToIntegrationEvent(domainEvent);
            if (integrationEvent != null)
            {
                var outboxMessage = new OutboxMessage
                {
                    Type = integrationEvent.GetType().AssemblyQualifiedName!,
                    Payload = JsonSerializer.Serialize(integrationEvent, integrationEvent.GetType()),
                    CorrelationId = domainEvent.CorrelationId,
                    CreatedAt = DateTime.UtcNow
                };

                await _context.OutboxMessages.AddAsync(outboxMessage, cancellationToken);

                _logger.LogInformation(
                    "Outbox message created for event {EventType}, CorrelationId: {CorrelationId}",
                    integrationEvent.GetType().Name, domainEvent.CorrelationId);
            }
        }
    }

    private static object? MapToIntegrationEvent(IDomainEvent domainEvent)
    {
        return domainEvent switch
        {
            PaymentConfirmedDomainEvent e => new PaymentConfirmedIntegrationEvent
            {
                PaymentId = e.PaymentId,
                TransactionId = e.TransactionId,
                Amount = e.Amount,
                CorrelationId = e.CorrelationId
            },
            PaymentFailedDomainEvent e => new PaymentFailedIntegrationEvent
            {
                PaymentId = e.PaymentId,
                TransactionId = e.TransactionId,
                Reason = e.Reason,
                CorrelationId = e.CorrelationId
            },
            _ => null
        };
    }
}
