using MediatR;
using MoneyFellows.Transactions.Application.DTOs;

namespace MoneyFellows.Transactions.Application.UseCases.CancelTransaction;

public record CancelTransactionCommand : IRequest<TransactionDto>
{
    public Guid TransactionId { get; init; }
    public string Reason { get; init; } = string.Empty;
}
