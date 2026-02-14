using FluentValidation;

namespace MoneyFellows.Transactions.Application.UseCases.CancelTransaction;

public class CancelTransactionCommandValidator : AbstractValidator<CancelTransactionCommand>
{
    public CancelTransactionCommandValidator()
    {
        RuleFor(x => x.TransactionId)
            .NotEmpty().WithMessage("Transaction ID is required.");

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Cancellation reason is required.")
            .MaximumLength(1000).WithMessage("Cancellation reason must not exceed 1000 characters.");
    }
}
