using FluentValidation;

namespace MoneyFellows.Transactions.Application.UseCases.AddTransactionItem;

public class AddTransactionItemCommandValidator : AbstractValidator<AddTransactionItemCommand>
{
    public AddTransactionItemCommandValidator()
    {
        RuleFor(x => x.TransactionId)
            .NotEmpty().WithMessage("Transaction ID is required.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Item description is required.")
            .MaximumLength(500).WithMessage("Item description must not exceed 500 characters.");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Item amount must be greater than zero.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Item quantity must be greater than zero.");
    }
}
