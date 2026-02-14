using MediatR;
using MoneyFellows.Transactions.Application.DTOs;

namespace MoneyFellows.Transactions.Application.UseCases.GetTransaction;

public record GetTransactionQuery : IRequest<TransactionDto?>
{
    public Guid TransactionId { get; init; }
}
