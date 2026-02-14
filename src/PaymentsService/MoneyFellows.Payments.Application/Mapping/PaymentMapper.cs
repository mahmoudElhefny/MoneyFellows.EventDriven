using MoneyFellows.Payments.Application.DTOs;
using MoneyFellows.Payments.Domain.Aggregates;

namespace MoneyFellows.Payments.Application.Mapping;

public static class PaymentMapper
{
    public static PaymentDto ToDto(this Payment payment)
    {
        return new PaymentDto
        {
            Id = payment.Id,
            TransactionId = payment.TransactionId,
            Amount = payment.Amount,
            Currency = payment.Currency,
            Status = payment.Status.ToString(),
            FailureReason = payment.FailureReason,
            CorrelationId = payment.CorrelationId,
            CreatedAt = payment.CreatedAt,
            UpdatedAt = payment.UpdatedAt
        };
    }
}
