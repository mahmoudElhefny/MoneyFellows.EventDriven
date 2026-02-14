using MediatR;
using MoneyFellows.Transactions.Application.DTOs;
using MoneyFellows.Transactions.Application.Mapping;
using MoneyFellows.Transactions.Domain.Repositories;

namespace MoneyFellows.Transactions.Application.UseCases.GetTransaction;

public class GetTransactionQueryHandler : IRequestHandler<GetTransactionQuery, TransactionDto?>
{
    private readonly ITransactionRepository _repository;

    public GetTransactionQueryHandler(ITransactionRepository repository)
    {
        _repository = repository;
    }

    public async Task<TransactionDto?> Handle(GetTransactionQuery request, CancellationToken cancellationToken)
    {
        var transaction = await _repository.GetByIdWithItemsAsync(request.TransactionId, cancellationToken);
        return transaction?.ToDto();
    }
}
