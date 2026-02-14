using MediatR;
using Microsoft.Extensions.Logging;
using MoneyFellows.Shared.Kernel;
using MoneyFellows.Transactions.Application.DTOs;
using MoneyFellows.Transactions.Application.Mapping;
using MoneyFellows.Transactions.Domain.Repositories;

namespace MoneyFellows.Transactions.Application.UseCases.SubmitTransaction;

public class SubmitTransactionCommandHandler : IRequestHandler<SubmitTransactionCommand, TransactionDto>
{
    private readonly ITransactionRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<SubmitTransactionCommandHandler> _logger;

    public SubmitTransactionCommandHandler(
        ITransactionRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<SubmitTransactionCommandHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<TransactionDto> Handle(SubmitTransactionCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Submitting transaction {TransactionId}", request.TransactionId);

        var transaction = await _repository.GetByIdWithItemsAsync(request.TransactionId, cancellationToken)
            ?? throw new DomainException($"Transaction with ID '{request.TransactionId}' not found.");

        transaction.Submit();

        await _repository.UpdateAsync(transaction, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Transaction {TransactionId} submitted with total amount {TotalAmount} {Currency}, CorrelationId: {CorrelationId}",
            transaction.Id, transaction.TotalAmount, transaction.Currency, transaction.CorrelationId);

        return transaction.ToDto();
    }
}
