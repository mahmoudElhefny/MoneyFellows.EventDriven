using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using MoneyFellows.Payments.Application.UseCases.StartPayment;
using MoneyFellows.Shared.Contracts.IntegrationEvents;

namespace MoneyFellows.Payments.Infrastructure.Messaging.Consumers;

public class TransactionSubmittedConsumer : IConsumer<TransactionSubmittedIntegrationEvent>
{
    private readonly IMediator _mediator;
    private readonly ILogger<TransactionSubmittedConsumer> _logger;

    public TransactionSubmittedConsumer(IMediator mediator, ILogger<TransactionSubmittedConsumer> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<TransactionSubmittedIntegrationEvent> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Processing TransactionSubmitted event for Transaction {TransactionId}, Amount: {Amount} {Currency}, CorrelationId: {CorrelationId}",
            message.TransactionId, message.TotalAmount, message.Currency, message.CorrelationId);

        var command = new StartPaymentCommand
        {
            TransactionId = message.TransactionId,
            Amount = message.TotalAmount,
            Currency = message.Currency,
            CorrelationId = message.CorrelationId
        };

        await _mediator.Send(command, context.CancellationToken);

        _logger.LogInformation(
            "Payment intent created for Transaction {TransactionId}, CorrelationId: {CorrelationId}",
            message.TransactionId, message.CorrelationId);
    }
}
