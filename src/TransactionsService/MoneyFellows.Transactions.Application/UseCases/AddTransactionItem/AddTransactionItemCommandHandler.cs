using MediatR;
using Microsoft.Extensions.Logging;
using MoneyFellows.Shared.Kernel;
using MoneyFellows.Transactions.Application.DTOs;
using MoneyFellows.Transactions.Application.Mapping;
using MoneyFellows.Transactions.Domain.Repositories;

namespace MoneyFellows.Transactions.Application.UseCases.AddTransactionItem;

public class AddTransactionItemCommandHandler : IRequestHandler<AddTransactionItemCommand, TransactionDto>
{
    private readonly ITransactionRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<AddTransactionItemCommandHandler> _logger;

    public AddTransactionItemCommandHandler(
        ITransactionRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<AddTransactionItemCommandHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<TransactionDto> Handle(AddTransactionItemCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Adding item to transaction {TransactionId}", request.TransactionId);

        var transaction = await _repository.GetByIdWithItemsAsync(request.TransactionId, cancellationToken)
            ?? throw new DomainException($"Transaction with ID '{request.TransactionId}' not found.");

        transaction.AddItem(request.Description, request.Amount, request.Quantity);

        await _repository.UpdateAsync(transaction, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Item added to transaction {TransactionId}, CorrelationId: {CorrelationId}",
            transaction.Id, transaction.CorrelationId);

        return transaction.ToDto();
    }
}
