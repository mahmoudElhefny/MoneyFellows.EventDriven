using MediatR;
using Microsoft.Extensions.Logging;
using MoneyFellows.Shared.Kernel;
using MoneyFellows.Transactions.Application.DTOs;
using MoneyFellows.Transactions.Application.Mapping;
using MoneyFellows.Transactions.Domain.Aggregates;
using MoneyFellows.Transactions.Domain.Repositories;

namespace MoneyFellows.Transactions.Application.UseCases.CreateTransaction;

public class CreateTransactionCommandHandler : IRequestHandler<CreateTransactionCommand, TransactionDto>
{
    private readonly ITransactionRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CreateTransactionCommandHandler> _logger;

    public CreateTransactionCommandHandler(
        ITransactionRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<CreateTransactionCommandHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<TransactionDto> Handle(CreateTransactionCommand request, CancellationToken cancellationToken)
    {
        var correlationId = string.IsNullOrEmpty(request.CorrelationId)
            ? Guid.NewGuid().ToString()
            : request.CorrelationId;

        _logger.LogInformation("Creating transaction with reference {Reference}, CorrelationId: {CorrelationId}",
            request.Reference, correlationId);

        var transaction = Transaction.Create(request.Reference, request.Currency, correlationId);

        await _repository.AddAsync(transaction, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Transaction {TransactionId} created successfully, CorrelationId: {CorrelationId}",
            transaction.Id, correlationId);

        return transaction.ToDto();
    }
}
