using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MoneyFellows.Shared.Contracts.IntegrationEvents;
using MoneyFellows.Shared.Kernel;
using MoneyFellows.Transactions.Domain.Events;
using MoneyFellows.Transactions.Infrastructure.Persistence;
using MoneyFellows.Transactions.Infrastructure.Persistence.Outbox;

namespace MoneyFellows.Transactions.Infrastructure.Messaging;

public class DomainEventDispatcher
{
    private readonly TransactionsDbContext _context;
    private readonly ILogger<DomainEventDispatcher> _logger;

    public DomainEventDispatcher(TransactionsDbContext context, ILogger<DomainEventDispatcher> logger)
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
            TransactionSubmittedDomainEvent e => new TransactionSubmittedIntegrationEvent
            {
                TransactionId = e.TransactionId,
                TotalAmount = e.TotalAmount,
                Currency = e.Currency,
                CorrelationId = e.CorrelationId
            },
            _ => null
        };
    }
}
