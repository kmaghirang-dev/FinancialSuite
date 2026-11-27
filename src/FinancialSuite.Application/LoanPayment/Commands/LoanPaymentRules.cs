using FluentValidation;
using FinancialSuite.Application.CreditCard.Commands;
using FinancialSuite.Application.Loan.Calculations;

namespace FinancialSuite.Application.LoanPayment.Commands
{
    // The editable payment fields, shared by the create and update commands.
    public interface ILoanPaymentFields
    {
        // Null on create = the first month not yet fully covered.
        int? PeriodNumber { get; }
        DateOnly PaymentDate { get; }
        decimal Amount { get; }
        string? ReferenceNumber { get; }
        string? Notes { get; }
    }

    public class LoanPaymentFieldsValidator : AbstractValidator<ILoanPaymentFields>
    {
        public LoanPaymentFieldsValidator()
        {
            // The upper bound is the loan's term, checked by the handler.
            RuleFor(x => x.PeriodNumber).InclusiveBetween(1, LoanTerms.MaxTermMonths).When(x => x.PeriodNumber != null);

            RuleFor(x => x.PaymentDate)
                .NotEmpty()
                .Must(date => date <= DateOnly.FromDateTime(DateTime.Today))
                .WithMessage("The payment date cannot be in the future.");

            RuleFor(x => x.Amount)
                .GreaterThan(0)
                .LessThanOrEqualTo(CreditCardRules.MaxAmount);

            RuleFor(x => x.ReferenceNumber).MaximumLength(100);
            RuleFor(x => x.Notes).MaximumLength(1000);
        }
    }
}
