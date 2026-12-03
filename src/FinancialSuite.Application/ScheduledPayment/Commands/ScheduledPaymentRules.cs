using FluentValidation;
using FinancialSuite.Application.CreditCard.Commands;
using FinancialSuite.Domain.Constants;

namespace FinancialSuite.Application.ScheduledPayment.Commands
{
    // The editable recurring payment fields, shared by the create and update commands.
    public interface IScheduledPaymentFields
    {
        // Income (Money In) or Expense (Money Out).
        string TransactionType { get; }
        string Name { get; }
        decimal Amount { get; }
        // The category chosen in the tree (any depth; must have no active subcategories).
        Guid TransactionCategoryId { get; }
        Guid PaymentMethodId { get; }
        // Day / Week / Month / Year x interval (Quarterly = Month x 3, Semi-Annually = Month x 6).
        string FrequencyUnit { get; }
        int FrequencyInterval { get; }
        // The next transaction to add; later ones follow the frequency from this date.
        DateOnly NextTransactionDate { get; }
        DateOnly? EndDate { get; }
        string? Remarks { get; }
    }

    public class ScheduledPaymentFieldsValidator : AbstractValidator<IScheduledPaymentFields>
    {
        public ScheduledPaymentFieldsValidator()
        {
            RuleFor(x => x.TransactionType)
                .Must(value => LedgerTransactionTypes.All.Contains(value))
                .WithMessage("'Transaction Type' must be Income or Expense.");

            RuleFor(x => x.Name)
                .Must(value => !string.IsNullOrWhiteSpace(value))
                .WithMessage("'Name' must not be empty.")
                .MaximumLength(200);

            RuleFor(x => x.Amount)
                .GreaterThan(0)
                .LessThanOrEqualTo(CreditCardRules.MaxAmount);

            RuleFor(x => x.TransactionCategoryId).NotEmpty().WithMessage("'Category' must not be empty.");
            RuleFor(x => x.PaymentMethodId).NotEmpty();

            RuleFor(x => x.FrequencyUnit)
                .Must(value => FrequencyUnits.All.Contains(value))
                .WithMessage("'Frequency Unit' must be Day, Week, Month or Year.");

            RuleFor(x => x.FrequencyInterval).InclusiveBetween(1, 1000);
            RuleFor(x => x.NextTransactionDate).NotEmpty();

            RuleFor(x => x.EndDate)
                .Must((fields, end) => end == null || end >= fields.NextTransactionDate)
                .WithMessage("'End Date' must be on or after the next transaction date.");

            RuleFor(x => x.Remarks).MaximumLength(1000);
        }
    }
}
