using MoneyFellows.Payments.Domain.Enums;
using MoneyFellows.Payments.Domain.Events;
using MoneyFellows.Shared.Kernel;

namespace MoneyFellows.Payments.Domain.Aggregates;

public class Payment : AggregateRoot
{
    public Guid TransactionId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = "EGP";
    public PaymentStatus Status { get; private set; }
    public string? FailureReason { get; private set; }
    public string CorrelationId { get; private set; } = string.Empty;

    private Payment() { }

    public static Payment Create(Guid transactionId, decimal amount, string currency, string correlationId)
    {
        if (transactionId == Guid.Empty)
            throw new DomainException("Transaction ID is required to create a payment.");

        if (amount <= 0)
            throw new DomainException("Payment amount must be greater than zero.");

        if (string.IsNullOrWhiteSpace(currency))
            throw new DomainException("Payment currency is required.");

        var payment = new Payment
        {
            TransactionId = transactionId,
            Amount = amount,
            Currency = currency,
            Status = PaymentStatus.Pending,
            CorrelationId = correlationId
        };

        payment.RaiseDomainEvent(new PaymentCreatedDomainEvent
        {
            PaymentId = payment.Id,
            TransactionId = transactionId,
            Amount = amount,
            CorrelationId = correlationId
        });

        return payment;
    }

    public void Confirm()
    {
        if (Status != PaymentStatus.Pending)
            throw new DomainException($"Cannot confirm a payment in '{Status}' status. Payment must be in 'Pending' status.");

        Status = PaymentStatus.Confirmed;
        SetUpdated();

        RaiseDomainEvent(new PaymentConfirmedDomainEvent
        {
            PaymentId = Id,
            TransactionId = TransactionId,
            Amount = Amount,
            CorrelationId = CorrelationId
        });
    }

    public void Fail(string reason)
    {
        if (Status != PaymentStatus.Pending)
            throw new DomainException($"Cannot fail a payment in '{Status}' status. Payment must be in 'Pending' status.");

        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Failure reason is required.");

        Status = PaymentStatus.Failed;
        FailureReason = reason;
        SetUpdated();

        RaiseDomainEvent(new PaymentFailedDomainEvent
        {
            PaymentId = Id,
            TransactionId = TransactionId,
            Reason = reason,
            CorrelationId = CorrelationId
        });
    }
}
