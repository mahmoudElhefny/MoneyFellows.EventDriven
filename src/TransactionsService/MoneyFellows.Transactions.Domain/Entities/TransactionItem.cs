using MoneyFellows.Shared.Kernel;

namespace MoneyFellows.Transactions.Domain.Entities;

public class TransactionItem : Entity
{
    public string Description { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public int Quantity { get; private set; }
    public decimal TotalPrice => Amount * Quantity;
    public Guid TransactionId { get; private set; }

    private TransactionItem() { }

    internal TransactionItem(string description, decimal amount, int quantity, Guid transactionId)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("Transaction item description cannot be empty.");

        if (amount <= 0)
            throw new DomainException("Transaction item amount must be greater than zero.");

        if (quantity <= 0)
            throw new DomainException("Transaction item quantity must be greater than zero.");

        Description = description;
        Amount = amount;
        Quantity = quantity;
        TransactionId = transactionId;
    }
}
