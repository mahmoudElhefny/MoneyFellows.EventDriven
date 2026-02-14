using MediatR;
using Microsoft.Extensions.Logging;
using MoneyFellows.Payments.Application.DTOs;
using MoneyFellows.Payments.Application.Mapping;
using MoneyFellows.Payments.Domain.Repositories;
using MoneyFellows.Shared.Kernel;

namespace MoneyFellows.Payments.Application.UseCases.FailPayment;

public class FailPaymentCommandHandler : IRequestHandler<FailPaymentCommand, PaymentDto>
{
    private readonly IPaymentRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<FailPaymentCommandHandler> _logger;

    public FailPaymentCommandHandler(
        IPaymentRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<FailPaymentCommandHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<PaymentDto> Handle(FailPaymentCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Failing payment {PaymentId}, Reason: {Reason}", request.PaymentId, request.Reason);

        var payment = await _repository.GetByIdAsync(request.PaymentId, cancellationToken)
            ?? throw new DomainException($"Payment with ID '{request.PaymentId}' not found.");

        payment.Fail(request.Reason);

        await _repository.UpdateAsync(payment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Payment {PaymentId} failed for Transaction {TransactionId}, Reason: {Reason}, CorrelationId: {CorrelationId}",
            payment.Id, payment.TransactionId, request.Reason, payment.CorrelationId);

        return payment.ToDto();
    }
}
