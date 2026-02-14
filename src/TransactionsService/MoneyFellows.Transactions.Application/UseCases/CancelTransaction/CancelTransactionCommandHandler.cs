using MediatR;
using Microsoft.Extensions.Logging;
using MoneyFellows.Shared.Kernel;
using MoneyFellows.Transactions.Application.DTOs;
using MoneyFellows.Transactions.Application.Mapping;
using MoneyFellows.Transactions.Domain.Repositories;

namespace MoneyFellows.Transactions.Application.UseCases.CancelTransaction;

public class CancelTransactionCommandHandler : IRequestHandler<CancelTransactionCommand, TransactionDto>
{
    private readonly ITransactionRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CancelTransactionCommandHandler> _logger;

    public CancelTransactionCommandHandler(
        ITransactionRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<CancelTransactionCommandHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<TransactionDto> Handle(CancelTransactionCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Cancelling transaction {TransactionId}", request.TransactionId);

        var transaction = await _repository.GetByIdWithItemsAsync(request.TransactionId, cancellationToken)
            ?? throw new DomainException($"Transaction with ID '{request.TransactionId}' not found.");

        transaction.Cancel(request.Reason);

        await _repository.UpdateAsync(transaction, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Transaction {TransactionId} cancelled. Reason: {Reason}, CorrelationId: {CorrelationId}",
            transaction.Id, request.Reason, transaction.CorrelationId);

        return transaction.ToDto();
    }
}
