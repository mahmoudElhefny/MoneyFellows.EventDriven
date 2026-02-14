using MediatR;
using Microsoft.Extensions.Logging;
using MoneyFellows.Payments.Application.DTOs;
using MoneyFellows.Payments.Application.Mapping;
using MoneyFellows.Payments.Domain.Aggregates;
using MoneyFellows.Payments.Domain.Repositories;
using MoneyFellows.Shared.Kernel;

namespace MoneyFellows.Payments.Application.UseCases.StartPayment;

public class StartPaymentCommandHandler : IRequestHandler<StartPaymentCommand, PaymentDto>
{
    private readonly IPaymentRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<StartPaymentCommandHandler> _logger;

    public StartPaymentCommandHandler(
        IPaymentRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<StartPaymentCommandHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<PaymentDto> Handle(StartPaymentCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Starting payment for Transaction {TransactionId}, Amount: {Amount} {Currency}, CorrelationId: {CorrelationId}",
            request.TransactionId, request.Amount, request.Currency, request.CorrelationId);

        // Idempotency check: if a payment already exists for this transaction, return it
        var existingPayment = await _repository.GetByTransactionIdAsync(request.TransactionId, cancellationToken);
        if (existingPayment is not null)
        {
            _logger.LogInformation(
                "Payment already exists for Transaction {TransactionId} (PaymentId: {PaymentId}), returning existing payment",
                request.TransactionId, existingPayment.Id);
            return existingPayment.ToDto();
        }

        var correlationId = string.IsNullOrEmpty(request.CorrelationId)
            ? Guid.NewGuid().ToString()
            : request.CorrelationId;

        var payment = Payment.Create(request.TransactionId, request.Amount, request.Currency, correlationId);

        await _repository.AddAsync(payment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Payment {PaymentId} created for Transaction {TransactionId}, CorrelationId: {CorrelationId}",
            payment.Id, request.TransactionId, correlationId);

        return payment.ToDto();
    }
}
