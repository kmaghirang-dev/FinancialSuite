using FluentValidation;
using FinancialSuite.Application.CreditCard.Commands;
using FinancialSuite.Domain.Constants;

namespace FinancialSuite.Application.LoanAdvanceAdjustment.Commands
{
    // The editable adjustment fields, shared by the create and update commands.
    public interface ILoanAdvanceAdjustmentFields
    {
        // Withdrawal (taken out of the advance) or Deposit (put back, interest).
        string Type { get; }
        DateOnly AdjustmentDate { get; }
        decimal Amount { get; }
        string? Notes { get; }
    }

    public class LoanAdvanceAdjustmentFieldsValidator : AbstractValidator<ILoanAdvanceAdjustmentFields>
    {
        public LoanAdvanceAdjustmentFieldsValidator()
        {
            RuleFor(x => x.Type)
                .Must(value => LoanAdjustmentTypes.All.Contains(value))
                .WithMessage("'Type' must be Withdrawal or Deposit.");

            RuleFor(x => x.AdjustmentDate)
                .NotEmpty()
                .Must(date => date <= DateOnly.FromDateTime(DateTime.Today))
                .WithMessage("The date cannot be in the future.");

            RuleFor(x => x.Amount)
                .GreaterThan(0)
                .LessThanOrEqualTo(CreditCardRules.MaxAmount);

            RuleFor(x => x.Notes).MaximumLength(1000);
        }
    }
}
