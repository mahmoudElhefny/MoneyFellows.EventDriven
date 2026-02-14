using MediatR;
using MoneyFellows.Transactions.Application.DTOs;

namespace MoneyFellows.Transactions.Application.UseCases.SubmitTransaction;

public record SubmitTransactionCommand : IRequest<TransactionDto>
{
    public Guid TransactionId { get; init; }
}
