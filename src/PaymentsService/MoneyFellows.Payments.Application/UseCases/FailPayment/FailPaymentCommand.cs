using MediatR;
using MoneyFellows.Payments.Application.DTOs;

namespace MoneyFellows.Payments.Application.UseCases.FailPayment;

public record FailPaymentCommand : IRequest<PaymentDto>
{
    public Guid PaymentId { get; init; }
    public string Reason { get; init; } = string.Empty;
}
