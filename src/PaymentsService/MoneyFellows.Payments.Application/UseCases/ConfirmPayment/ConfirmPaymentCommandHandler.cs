using MediatR;
using Microsoft.Extensions.Logging;
using MoneyFellows.Payments.Application.DTOs;
using MoneyFellows.Payments.Application.Mapping;
using MoneyFellows.Payments.Domain.Repositories;
using MoneyFellows.Shared.Kernel;

namespace MoneyFellows.Payments.Application.UseCases.ConfirmPayment;

public class ConfirmPaymentCommandHandler : IRequestHandler<ConfirmPaymentCommand, PaymentDto>
{
    private readonly IPaymentRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<ConfirmPaymentCommandHandler> _logger;

    public ConfirmPaymentCommandHandler(
        IPaymentRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<ConfirmPaymentCommandHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<PaymentDto> Handle(ConfirmPaymentCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Confirming payment {PaymentId}", request.PaymentId);

        var payment = await _repository.GetByIdAsync(request.PaymentId, cancellationToken)
            ?? throw new DomainException($"Payment with ID '{request.PaymentId}' not found.");

        payment.Confirm();

        await _repository.UpdateAsync(payment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Payment {PaymentId} confirmed for Transaction {TransactionId}, CorrelationId: {CorrelationId}",
            payment.Id, payment.TransactionId, payment.CorrelationId);

        return payment.ToDto();
    }
}
