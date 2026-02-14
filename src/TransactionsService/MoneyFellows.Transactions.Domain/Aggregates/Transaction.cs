using MoneyFellows.Shared.Kernel;
using MoneyFellows.Transactions.Domain.Entities;
using MoneyFellows.Transactions.Domain.Enums;
using MoneyFellows.Transactions.Domain.Events;

namespace MoneyFellows.Transactions.Domain.Aggregates;

public class Transaction : AggregateRoot
{
    private List<TransactionItem> _items = new();

    public string Reference { get; private set; } = string.Empty;
    public string Currency { get; private set; } = "EGP";
    public TransactionStatus Status { get; private set; }
    public decimal TotalAmount => _items.Sum(i => i.TotalPrice);
    public IReadOnlyCollection<TransactionItem> Items => _items.AsReadOnly();
    public string? CancellationReason { get; private set; }
    public string? FailureReason { get; private set; }
    public string CorrelationId { get; private set; } = string.Empty;

    private Transaction() { }

    public static Transaction Create(string reference, string currency, string correlationId)
    {
        if (string.IsNullOrWhiteSpace(reference))
            throw new DomainException("Transaction reference cannot be empty.");

        if (string.IsNullOrWhiteSpace(currency))
            throw new DomainException("Transaction currency cannot be empty.");

        var transaction = new Transaction
        {
            Reference = reference,
            Currency = currency,
            Status = TransactionStatus.Draft,
            CorrelationId = correlationId
        };

        transaction.RaiseDomainEvent(new TransactionCreatedDomainEvent
        {
            TransactionId = transaction.Id,
            CorrelationId = correlationId
        });

        return transaction;
    }

    public TransactionItem AddItem(string description, decimal amount, int quantity)
    {
        if (Status != TransactionStatus.Draft)
            throw new DomainException($"Cannot add items to a transaction in '{Status}' status. Transaction must be in 'Draft' status.");

        var item = new TransactionItem(description, amount, quantity, Id);
        _items.Add(item);
        SetUpdated();

        return item;
    }

    public void Submit()
    {
        if (Status != TransactionStatus.Draft)
            throw new DomainException($"Cannot submit a transaction in '{Status}' status. Transaction must be in 'Draft' status.");

        if (!_items.Any())
            throw new DomainException("Cannot submit a transaction with no items. Add at least one item before submitting.");

        if (TotalAmount <= 0)
            throw new DomainException("Cannot submit a transaction with a total amount of zero or less.");

        Status = TransactionStatus.Submitted;
        SetUpdated();

        RaiseDomainEvent(new TransactionSubmittedDomainEvent
        {
            TransactionId = Id,
            TotalAmount = TotalAmount,
            Currency = Currency,
            CorrelationId = CorrelationId
        });
    }

    public void Cancel(string reason)
    {
        if (Status != TransactionStatus.Draft && Status != TransactionStatus.Submitted)
            throw new DomainException($"Cannot cancel a transaction in '{Status}' status. Transaction must be in 'Draft' or 'Submitted' status.");

        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Cancellation reason is required.");

        Status = TransactionStatus.Cancelled;
        CancellationReason = reason;
        SetUpdated();

        RaiseDomainEvent(new TransactionCancelledDomainEvent
        {
            TransactionId = Id,
            Reason = reason,
            CorrelationId = CorrelationId
        });
    }

    public void MarkPaymentStarted()
    {
        if (Status != TransactionStatus.Submitted)
            throw new DomainException($"Cannot start payment for a transaction in '{Status}' status. Transaction must be in 'Submitted' status.");

        Status = TransactionStatus.PaymentStarted;
        SetUpdated();
    }

    public void MarkCompleted()
    {
        if (Status != TransactionStatus.PaymentStarted && Status != TransactionStatus.Submitted)
            throw new DomainException($"Cannot complete a transaction in '{Status}' status.");

        Status = TransactionStatus.Completed;
        SetUpdated();

        RaiseDomainEvent(new TransactionCompletedDomainEvent
        {
            TransactionId = Id,
            CorrelationId = CorrelationId
        });
    }

    public void MarkFailed(string reason)
    {
        if (Status != TransactionStatus.PaymentStarted && Status != TransactionStatus.Submitted)
            throw new DomainException($"Cannot fail a transaction in '{Status}' status.");

        Status = TransactionStatus.Failed;
        FailureReason = reason;
        SetUpdated();

        RaiseDomainEvent(new TransactionFailedDomainEvent
        {
            TransactionId = Id,
            Reason = reason,
            CorrelationId = CorrelationId
        });
    }
}
