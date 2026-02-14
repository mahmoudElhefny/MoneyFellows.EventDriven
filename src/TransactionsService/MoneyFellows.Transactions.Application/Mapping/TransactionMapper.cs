using MoneyFellows.Transactions.Application.DTOs;
using MoneyFellows.Transactions.Domain.Aggregates;

namespace MoneyFellows.Transactions.Application.Mapping;

public static class TransactionMapper
{
    public static TransactionDto ToDto(this Transaction transaction)
    {
        return new TransactionDto
        {
            Id = transaction.Id,
            Reference = transaction.Reference,
            Currency = transaction.Currency,
            Status = transaction.Status.ToString(),
            TotalAmount = transaction.TotalAmount,
            CorrelationId = transaction.CorrelationId,
            CreatedAt = transaction.CreatedAt,
            UpdatedAt = transaction.UpdatedAt,
            Items = transaction.Items.Select(i => new TransactionItemDto
            {
                Id = i.Id,
                Description = i.Description,
                Amount = i.Amount,
                Quantity = i.Quantity,
                TotalPrice = i.TotalPrice
            }).ToList()
        };
    }
}
