namespace MoneyFellows.Transactions.Domain.Enums;

public enum TransactionStatus
{
    Draft = 0,
    Submitted = 1,
    PaymentStarted = 2,
    Completed = 3,
    Cancelled = 4,
    Failed = 5
}
