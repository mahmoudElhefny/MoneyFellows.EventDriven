using MoneyFellows.Payments.Domain.Aggregates;
using MoneyFellows.Payments.Domain.Enums;
using MoneyFellows.Payments.Domain.Events;
using MoneyFellows.Shared.Kernel;

namespace MoneyFellows.Payments.Domain.Tests;

public class PaymentAggregateTests
{
    private static readonly Guid ValidTransactionId = Guid.NewGuid();
    private const decimal ValidAmount = 250.00m;
    private const string ValidCurrency = "EGP";
    private const string ValidCorrelationId = "corr-456";

    [Fact]
    public void Create_WithValidParameters_ShouldCreatePendingPayment()
    {
        var payment = Payment.Create(ValidTransactionId, ValidAmount, ValidCurrency, ValidCorrelationId);

        Assert.NotEqual(Guid.Empty, payment.Id);
        Assert.Equal(ValidTransactionId, payment.TransactionId);
        Assert.Equal(ValidAmount, payment.Amount);
        Assert.Equal(ValidCurrency, payment.Currency);
        Assert.Equal(PaymentStatus.Pending, payment.Status);
        Assert.Equal(ValidCorrelationId, payment.CorrelationId);
        Assert.Null(payment.FailureReason);
    }

    [Fact]
    public void Create_ShouldRaisePaymentCreatedDomainEvent()
    {
        var payment = Payment.Create(ValidTransactionId, ValidAmount, ValidCurrency, ValidCorrelationId);

        var domainEvent = Assert.Single(payment.DomainEvents);
        var createdEvent = Assert.IsType<PaymentCreatedDomainEvent>(domainEvent);
        Assert.Equal(payment.Id, createdEvent.PaymentId);
        Assert.Equal(ValidTransactionId, createdEvent.TransactionId);
        Assert.Equal(ValidAmount, createdEvent.Amount);
    }

    [Fact]
    public void Create_WithEmptyTransactionId_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() =>
            Payment.Create(Guid.Empty, ValidAmount, ValidCurrency, ValidCorrelationId));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100.50)]
    public void Create_WithInvalidAmount_ShouldThrowDomainException(decimal amount)
    {
        Assert.Throws<DomainException>(() =>
            Payment.Create(ValidTransactionId, amount, ValidCurrency, ValidCorrelationId));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithEmptyCurrency_ShouldThrowDomainException(string? currency)
    {
        Assert.Throws<DomainException>(() =>
            Payment.Create(ValidTransactionId, ValidAmount, currency!, ValidCorrelationId));
    }

    [Fact]
    public void Confirm_WhenPending_ShouldTransitionToConfirmed()
    {
        var payment = Payment.Create(ValidTransactionId, ValidAmount, ValidCurrency, ValidCorrelationId);
        payment.ClearDomainEvents();

        payment.Confirm();

        Assert.Equal(PaymentStatus.Confirmed, payment.Status);
    }

    [Fact]
    public void Confirm_ShouldRaisePaymentConfirmedDomainEvent()
    {
        var payment = Payment.Create(ValidTransactionId, ValidAmount, ValidCurrency, ValidCorrelationId);
        payment.ClearDomainEvents();

        payment.Confirm();

        var domainEvent = Assert.Single(payment.DomainEvents);
        var confirmedEvent = Assert.IsType<PaymentConfirmedDomainEvent>(domainEvent);
        Assert.Equal(payment.Id, confirmedEvent.PaymentId);
        Assert.Equal(ValidTransactionId, confirmedEvent.TransactionId);
        Assert.Equal(ValidAmount, confirmedEvent.Amount);
    }

    [Fact]
    public void Confirm_WhenAlreadyConfirmed_ShouldThrowDomainException()
    {
        var payment = Payment.Create(ValidTransactionId, ValidAmount, ValidCurrency, ValidCorrelationId);
        payment.Confirm();

        Assert.Throws<DomainException>(() => payment.Confirm());
    }

    [Fact]
    public void Confirm_WhenFailed_ShouldThrowDomainException()
    {
        var payment = Payment.Create(ValidTransactionId, ValidAmount, ValidCurrency, ValidCorrelationId);
        payment.Fail("Some reason");

        Assert.Throws<DomainException>(() => payment.Confirm());
    }

    [Fact]
    public void Fail_WhenPending_ShouldTransitionToFailed()
    {
        var payment = Payment.Create(ValidTransactionId, ValidAmount, ValidCurrency, ValidCorrelationId);
        payment.ClearDomainEvents();

        payment.Fail("Insufficient funds");

        Assert.Equal(PaymentStatus.Failed, payment.Status);
        Assert.Equal("Insufficient funds", payment.FailureReason);
    }

    [Fact]
    public void Fail_ShouldRaisePaymentFailedDomainEvent()
    {
        var payment = Payment.Create(ValidTransactionId, ValidAmount, ValidCurrency, ValidCorrelationId);
        payment.ClearDomainEvents();

        payment.Fail("Card declined");

        var domainEvent = Assert.Single(payment.DomainEvents);
        var failedEvent = Assert.IsType<PaymentFailedDomainEvent>(domainEvent);
        Assert.Equal(payment.Id, failedEvent.PaymentId);
        Assert.Equal(ValidTransactionId, failedEvent.TransactionId);
        Assert.Equal("Card declined", failedEvent.Reason);
    }

    [Fact]
    public void Fail_WhenAlreadyFailed_ShouldThrowDomainException()
    {
        var payment = Payment.Create(ValidTransactionId, ValidAmount, ValidCurrency, ValidCorrelationId);
        payment.Fail("First failure");

        Assert.Throws<DomainException>(() => payment.Fail("Second failure"));
    }

    [Fact]
    public void Fail_WhenConfirmed_ShouldThrowDomainException()
    {
        var payment = Payment.Create(ValidTransactionId, ValidAmount, ValidCurrency, ValidCorrelationId);
        payment.Confirm();

        Assert.Throws<DomainException>(() => payment.Fail("Too late"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Fail_WithEmptyReason_ShouldThrowDomainException(string? reason)
    {
        var payment = Payment.Create(ValidTransactionId, ValidAmount, ValidCurrency, ValidCorrelationId);

        Assert.Throws<DomainException>(() => payment.Fail(reason!));
    }

    // Idempotency: cannot change state once terminal
    [Fact]
    public void Confirmed_IsTerminalState_CannotTransitionFurther()
    {
        var payment = Payment.Create(ValidTransactionId, ValidAmount, ValidCurrency, ValidCorrelationId);
        payment.Confirm();

        Assert.Throws<DomainException>(() => payment.Confirm());
        Assert.Throws<DomainException>(() => payment.Fail("Reason"));
    }

    [Fact]
    public void Failed_IsTerminalState_CannotTransitionFurther()
    {
        var payment = Payment.Create(ValidTransactionId, ValidAmount, ValidCurrency, ValidCorrelationId);
        payment.Fail("Reason");

        Assert.Throws<DomainException>(() => payment.Confirm());
        Assert.Throws<DomainException>(() => payment.Fail("Another reason"));
    }
}
