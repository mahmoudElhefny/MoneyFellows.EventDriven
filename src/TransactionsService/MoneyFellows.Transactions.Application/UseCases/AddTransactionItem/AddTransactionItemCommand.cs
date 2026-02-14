using MediatR;
using MoneyFellows.Transactions.Application.DTOs;

namespace MoneyFellows.Transactions.Application.UseCases.AddTransactionItem;

public record AddTransactionItemCommand : IRequest<TransactionDto>
{
    public Guid TransactionId { get; init; }
    public string Description { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public int Quantity { get; init; }
}
