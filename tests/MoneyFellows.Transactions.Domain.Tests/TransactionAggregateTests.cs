using MoneyFellows.Shared.Kernel;
using MoneyFellows.Transactions.Domain.Aggregates;
using MoneyFellows.Transactions.Domain.Enums;
using MoneyFellows.Transactions.Domain.Events;

namespace MoneyFellows.Transactions.Domain.Tests;

public class TransactionAggregateTests
{
    private const string ValidReference = "TXN-001";
    private const string ValidCurrency = "EGP";
    private const string ValidCorrelationId = "corr-123";

    [Fact]
    public void Create_WithValidParameters_ShouldCreateDraftTransaction()
    {
        var transaction = Transaction.Create(ValidReference, ValidCurrency, ValidCorrelationId);

        Assert.NotEqual(Guid.Empty, transaction.Id);
        Assert.Equal(ValidReference, transaction.Reference);
        Assert.Equal(ValidCurrency, transaction.Currency);
        Assert.Equal(TransactionStatus.Draft, transaction.Status);
        Assert.Equal(ValidCorrelationId, transaction.CorrelationId);
        Assert.Empty(transaction.Items);
        Assert.Equal(0, transaction.TotalAmount);
    }

    [Fact]
    public void Create_ShouldRaiseTransactionCreatedDomainEvent()
    {
        var transaction = Transaction.Create(ValidReference, ValidCurrency, ValidCorrelationId);

        var domainEvent = Assert.Single(transaction.DomainEvents);
        var createdEvent = Assert.IsType<TransactionCreatedDomainEvent>(domainEvent);
        Assert.Equal(transaction.Id, createdEvent.TransactionId);
        Assert.Equal(ValidCorrelationId, createdEvent.CorrelationId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithEmptyReference_ShouldThrowDomainException(string? reference)
    {
        Assert.Throws<DomainException>(() =>
            Transaction.Create(reference!, ValidCurrency, ValidCorrelationId));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithEmptyCurrency_ShouldThrowDomainException(string? currency)
    {
        Assert.Throws<DomainException>(() =>
            Transaction.Create(ValidReference, currency!, ValidCorrelationId));
    }

    [Fact]
    public void AddItem_WhenDraft_ShouldAddItemSuccessfully()
    {
        var transaction = Transaction.Create(ValidReference, ValidCurrency, ValidCorrelationId);

        var item = transaction.AddItem("Test Item", 100.00m, 2);

        Assert.Single(transaction.Items);
        Assert.Equal("Test Item", item.Description);
        Assert.Equal(100.00m, item.Amount);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(200.00m, transaction.TotalAmount);
    }

    [Fact]
    public void AddItem_MultipleItems_ShouldCalculateTotalCorrectly()
    {
        var transaction = Transaction.Create(ValidReference, ValidCurrency, ValidCorrelationId);

        transaction.AddItem("Item 1", 50.00m, 2);
        transaction.AddItem("Item 2", 75.00m, 1);

        Assert.Equal(2, transaction.Items.Count);
        Assert.Equal(175.00m, transaction.TotalAmount);
    }

    [Fact]
    public void AddItem_WhenNotDraft_ShouldThrowDomainException()
    {
        var transaction = CreateSubmittedTransaction();

        var exception = Assert.Throws<DomainException>(() =>
            transaction.AddItem("New Item", 100.00m, 1));

        Assert.Contains("Draft", exception.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AddItem_WithInvalidAmount_ShouldThrowDomainException(decimal amount)
    {
        var transaction = Transaction.Create(ValidReference, ValidCurrency, ValidCorrelationId);

        Assert.Throws<DomainException>(() =>
            transaction.AddItem("Item", amount, 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AddItem_WithInvalidQuantity_ShouldThrowDomainException(int quantity)
    {
        var transaction = Transaction.Create(ValidReference, ValidCurrency, ValidCorrelationId);

        Assert.Throws<DomainException>(() =>
            transaction.AddItem("Item", 100.00m, quantity));
    }

    [Fact]
    public void AddItem_WithEmptyDescription_ShouldThrowDomainException()
    {
        var transaction = Transaction.Create(ValidReference, ValidCurrency, ValidCorrelationId);

        Assert.Throws<DomainException>(() =>
            transaction.AddItem("", 100.00m, 1));
    }

    [Fact]
    public void Submit_WhenDraftWithItems_ShouldTransitionToSubmitted()
    {
        var transaction = Transaction.Create(ValidReference, ValidCurrency, ValidCorrelationId);
        transaction.AddItem("Item", 100.00m, 1);
        transaction.ClearDomainEvents();

        transaction.Submit();

        Assert.Equal(TransactionStatus.Submitted, transaction.Status);
    }

    [Fact]
    public void Submit_ShouldRaiseTransactionSubmittedDomainEvent()
    {
        var transaction = Transaction.Create(ValidReference, ValidCurrency, ValidCorrelationId);
        transaction.AddItem("Item", 100.00m, 2);
        transaction.ClearDomainEvents();

        transaction.Submit();

        var domainEvent = Assert.Single(transaction.DomainEvents);
        var submittedEvent = Assert.IsType<TransactionSubmittedDomainEvent>(domainEvent);
        Assert.Equal(transaction.Id, submittedEvent.TransactionId);
        Assert.Equal(200.00m, submittedEvent.TotalAmount);
        Assert.Equal(ValidCurrency, submittedEvent.Currency);
    }

    [Fact]
    public void Submit_WithNoItems_ShouldThrowDomainException()
    {
        var transaction = Transaction.Create(ValidReference, ValidCurrency, ValidCorrelationId);

        Assert.Throws<DomainException>(() => transaction.Submit());
    }

    [Fact]
    public void Submit_WhenAlreadySubmitted_ShouldThrowDomainException()
    {
        var transaction = CreateSubmittedTransaction();

        Assert.Throws<DomainException>(() => transaction.Submit());
    }

    [Fact]
    public void Cancel_WhenDraft_ShouldTransitionToCancelled()
    {
        var transaction = Transaction.Create(ValidReference, ValidCurrency, ValidCorrelationId);
        transaction.ClearDomainEvents();

        transaction.Cancel("No longer needed");

        Assert.Equal(TransactionStatus.Cancelled, transaction.Status);
        Assert.Equal("No longer needed", transaction.CancellationReason);
    }

    [Fact]
    public void Cancel_WhenSubmitted_ShouldTransitionToCancelled()
    {
        var transaction = CreateSubmittedTransaction();
        transaction.ClearDomainEvents();

        transaction.Cancel("Customer request");

        Assert.Equal(TransactionStatus.Cancelled, transaction.Status);
    }

    [Fact]
    public void Cancel_ShouldRaiseTransactionCancelledDomainEvent()
    {
        var transaction = Transaction.Create(ValidReference, ValidCurrency, ValidCorrelationId);
        transaction.ClearDomainEvents();

        transaction.Cancel("Reason");

        var domainEvent = Assert.Single(transaction.DomainEvents);
        var cancelledEvent = Assert.IsType<TransactionCancelledDomainEvent>(domainEvent);
        Assert.Equal(transaction.Id, cancelledEvent.TransactionId);
        Assert.Equal("Reason", cancelledEvent.Reason);
    }

    [Fact]
    public void Cancel_WhenCompleted_ShouldThrowDomainException()
    {
        var transaction = CreateCompletedTransaction();

        Assert.Throws<DomainException>(() =>
            transaction.Cancel("Trying to cancel completed"));
    }

    [Fact]
    public void Cancel_WithEmptyReason_ShouldThrowDomainException()
    {
        var transaction = Transaction.Create(ValidReference, ValidCurrency, ValidCorrelationId);

        Assert.Throws<DomainException>(() => transaction.Cancel(""));
    }

    [Fact]
    public void MarkPaymentStarted_WhenSubmitted_ShouldTransitionToPaymentStarted()
    {
        var transaction = CreateSubmittedTransaction();

        transaction.MarkPaymentStarted();

        Assert.Equal(TransactionStatus.PaymentStarted, transaction.Status);
    }

    [Fact]
    public void MarkPaymentStarted_WhenNotSubmitted_ShouldThrowDomainException()
    {
        var transaction = Transaction.Create(ValidReference, ValidCurrency, ValidCorrelationId);

        Assert.Throws<DomainException>(() => transaction.MarkPaymentStarted());
    }

    [Fact]
    public void MarkCompleted_WhenPaymentStarted_ShouldTransitionToCompleted()
    {
        var transaction = CreateSubmittedTransaction();
        transaction.MarkPaymentStarted();
        transaction.ClearDomainEvents();

        transaction.MarkCompleted();

        Assert.Equal(TransactionStatus.Completed, transaction.Status);
    }

    [Fact]
    public void MarkCompleted_ShouldRaiseTransactionCompletedDomainEvent()
    {
        var transaction = CreateSubmittedTransaction();
        transaction.MarkPaymentStarted();
        transaction.ClearDomainEvents();

        transaction.MarkCompleted();

        var domainEvent = Assert.Single(transaction.DomainEvents);
        Assert.IsType<TransactionCompletedDomainEvent>(domainEvent);
    }

    [Fact]
    public void MarkFailed_WhenPaymentStarted_ShouldTransitionToFailed()
    {
        var transaction = CreateSubmittedTransaction();
        transaction.MarkPaymentStarted();
        transaction.ClearDomainEvents();

        transaction.MarkFailed("Insufficient funds");

        Assert.Equal(TransactionStatus.Failed, transaction.Status);
        Assert.Equal("Insufficient funds", transaction.FailureReason);
    }

    [Fact]
    public void MarkFailed_WhenDraft_ShouldThrowDomainException()
    {
        var transaction = Transaction.Create(ValidReference, ValidCurrency, ValidCorrelationId);

        Assert.Throws<DomainException>(() => transaction.MarkFailed("Reason"));
    }

    // State transition matrix tests
    [Fact]
    public void Cancel_AfterPaymentStarted_ShouldThrowDomainException()
    {
        var transaction = CreateSubmittedTransaction();
        transaction.MarkPaymentStarted();

        Assert.Throws<DomainException>(() => transaction.Cancel("Too late"));
    }

    [Fact]
    public void AddItem_AfterCancelled_ShouldThrowDomainException()
    {
        var transaction = Transaction.Create(ValidReference, ValidCurrency, ValidCorrelationId);
        transaction.Cancel("Cancelled");

        Assert.Throws<DomainException>(() =>
            transaction.AddItem("Item", 100.00m, 1));
    }

    // Helper methods
    private static Transaction CreateSubmittedTransaction()
    {
        var transaction = Transaction.Create(ValidReference, ValidCurrency, ValidCorrelationId);
        transaction.AddItem("Item", 100.00m, 1);
        transaction.Submit();
        return transaction;
    }

    private static Transaction CreateCompletedTransaction()
    {
        var transaction = CreateSubmittedTransaction();
        transaction.MarkPaymentStarted();
        transaction.MarkCompleted();
        return transaction;
    }
}
