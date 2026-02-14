using FluentValidation;

namespace MoneyFellows.Transactions.Application.UseCases.CreateTransaction;

public class CreateTransactionCommandValidator : AbstractValidator<CreateTransactionCommand>
{
    public CreateTransactionCommandValidator()
    {
        RuleFor(x => x.Reference)
            .NotEmpty().WithMessage("Transaction reference is required.")
            .MaximumLength(100).WithMessage("Transaction reference must not exceed 100 characters.");

        RuleFor(x => x.Currency)
            .NotEmpty().WithMessage("Currency is required.")
            .Length(3).WithMessage("Currency must be a 3-letter code.");
    }
}
