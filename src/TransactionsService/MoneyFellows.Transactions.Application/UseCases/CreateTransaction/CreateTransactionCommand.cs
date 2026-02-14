using MediatR;
using MoneyFellows.Transactions.Application.DTOs;

namespace MoneyFellows.Transactions.Application.UseCases.CreateTransaction;

public record CreateTransactionCommand : IRequest<TransactionDto>
{
    public string Reference { get; init; } = string.Empty;
    public string Currency { get; init; } = "EGP";
    public string CorrelationId { get; init; } = string.Empty;
}
