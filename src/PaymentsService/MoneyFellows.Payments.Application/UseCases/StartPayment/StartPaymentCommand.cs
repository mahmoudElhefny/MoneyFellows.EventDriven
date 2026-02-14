using MediatR;
using MoneyFellows.Payments.Application.DTOs;

namespace MoneyFellows.Payments.Application.UseCases.StartPayment;

public record StartPaymentCommand : IRequest<PaymentDto>
{
    public Guid TransactionId { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "EGP";
    public string CorrelationId { get; init; } = string.Empty;
}
