using FluentValidation;
using FinancialSuite.Application.CreditCard.Commands;
using FinancialSuite.Domain.Constants;

namespace FinancialSuite.Application.LedgerTransaction.Commands
{
    // The editable transaction fields, shared by the create and update commands.
    public interface ILedgerTransactionFields
    {
        string TransactionType { get; }
        DateOnly TransactionDate { get; }
        string Description { get; }
        decimal Amount { get; }
        // The category chosen in the tree (any depth; must have no active subcategories).
        Guid TransactionCategoryId { get; }
        Guid PaymentMethodId { get; }
        // Optional link to a recurring payment of the same type.
        Guid? ScheduledPaymentId { get; }
        string? ExternalReference { get; }
        string? Remarks { get; }
    }

    public class LedgerTransactionFieldsValidator : AbstractValidator<ILedgerTransactionFields>
    {
        public LedgerTransactionFieldsValidator()
        {
            RuleFor(x => x.TransactionType)
                .Must(value => LedgerTransactionTypes.All.Contains(value))
                .WithMessage("'Transaction Type' must be Income or Expense.");

            RuleFor(x => x.TransactionDate).NotEmpty();

            RuleFor(x => x.Description)
                .Must(value => !string.IsNullOrWhiteSpace(value))
                .WithMessage("'Description' must not be empty.")
                .MaximumLength(200);

            RuleFor(x => x.Amount)
                .GreaterThan(0)
                .LessThanOrEqualTo(CreditCardRules.MaxAmount);

            RuleFor(x => x.TransactionCategoryId).NotEmpty().WithMessage("'Category' must not be empty.");
            RuleFor(x => x.PaymentMethodId).NotEmpty();
            RuleFor(x => x.ExternalReference).MaximumLength(100);
            RuleFor(x => x.Remarks).MaximumLength(1000);
        }
    }
}
