using MassTransit;
using Microsoft.Extensions.Logging;
using MoneyFellows.Shared.Contracts.IntegrationEvents;
using MoneyFellows.Shared.Kernel;
using MoneyFellows.Transactions.Domain.Repositories;

namespace MoneyFellows.Transactions.Infrastructure.Messaging.Consumers;

public class PaymentFailedConsumer : IConsumer<PaymentFailedIntegrationEvent>
{
    private readonly ITransactionRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<PaymentFailedConsumer> _logger;

    public PaymentFailedConsumer(
        ITransactionRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<PaymentFailedConsumer> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentFailedIntegrationEvent> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Processing PaymentFailed for Transaction {TransactionId}, Payment {PaymentId}, Reason: {Reason}, CorrelationId: {CorrelationId}",
            message.TransactionId, message.PaymentId, message.Reason, message.CorrelationId);

        var transaction = await _repository.GetByIdWithItemsAsync(message.TransactionId, context.CancellationToken);
        if (transaction is null)
        {
            _logger.LogWarning("Transaction {TransactionId} not found for PaymentFailed event", message.TransactionId);
            return;
        }

        try
        {
            transaction.MarkFailed(message.Reason);
            await _repository.UpdateAsync(transaction, context.CancellationToken);
            await _unitOfWork.SaveChangesAsync(context.CancellationToken);

            _logger.LogInformation(
                "Transaction {TransactionId} marked as Failed, CorrelationId: {CorrelationId}",
                message.TransactionId, message.CorrelationId);
        }
        catch (DomainException ex)
        {
            _logger.LogWarning(ex,
                "Could not mark transaction {TransactionId} as failed (likely already processed): {Message}",
                message.TransactionId, ex.Message);
        }
    }
}
