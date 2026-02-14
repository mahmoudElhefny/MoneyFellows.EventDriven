using MassTransit;
using Microsoft.Extensions.Logging;
using MoneyFellows.Shared.Contracts.IntegrationEvents;
using MoneyFellows.Shared.Kernel;
using MoneyFellows.Transactions.Domain.Repositories;

namespace MoneyFellows.Transactions.Infrastructure.Messaging.Consumers;

public class PaymentConfirmedConsumer : IConsumer<PaymentConfirmedIntegrationEvent>
{
    private readonly ITransactionRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<PaymentConfirmedConsumer> _logger;

    public PaymentConfirmedConsumer(
        ITransactionRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<PaymentConfirmedConsumer> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentConfirmedIntegrationEvent> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Processing PaymentConfirmed for Transaction {TransactionId}, Payment {PaymentId}, CorrelationId: {CorrelationId}",
            message.TransactionId, message.PaymentId, message.CorrelationId);

        var transaction = await _repository.GetByIdWithItemsAsync(message.TransactionId, context.CancellationToken);
        if (transaction is null)
        {
            _logger.LogWarning("Transaction {TransactionId} not found for PaymentConfirmed event", message.TransactionId);
            return;
        }

        try
        {
            transaction.MarkCompleted();
            await _repository.UpdateAsync(transaction, context.CancellationToken);
            await _unitOfWork.SaveChangesAsync(context.CancellationToken);

            _logger.LogInformation(
                "Transaction {TransactionId} marked as Completed, CorrelationId: {CorrelationId}",
                message.TransactionId, message.CorrelationId);
        }
        catch (DomainException ex)
        {
            _logger.LogWarning(ex,
                "Could not mark transaction {TransactionId} as completed (likely already processed): {Message}",
                message.TransactionId, ex.Message);
        }
    }
}
