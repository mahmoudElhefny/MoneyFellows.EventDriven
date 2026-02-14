using MediatR;
using MoneyFellows.Payments.Application.DTOs;

namespace MoneyFellows.Payments.Application.UseCases.ConfirmPayment;

public record ConfirmPaymentCommand : IRequest<PaymentDto>
{
    public Guid PaymentId { get; init; }
}
