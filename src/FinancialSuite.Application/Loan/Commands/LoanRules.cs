using FluentValidation;
using FinancialSuite.Application.CreditCard.Commands;
using FinancialSuite.Application.Loan.Calculations;
using FinancialSuite.Domain.Constants;

namespace FinancialSuite.Application.Loan.Commands
{
    // The editable loan fields, shared by the create and update commands. Any one of TotalAmount, MonthlyAmortization
    // and TermValue may be left empty; it is calculated from the other two.
    public interface ILoanFields
    {
        string Name { get; }
        Guid LoanTypeId { get; }
        decimal? TotalAmount { get; }
        decimal? MonthlyAmortization { get; }
        int? TermValue { get; }
        // "Years" or "Months": the unit TermValue is entered in.
        string TermUnit { get; }
        DateOnly StartDate { get; }
        int PaymentDueDay { get; }
        string? PaymentMethod { get; }
        string? Notes { get; }
    }

    public class LoanFieldsValidator : AbstractValidator<ILoanFields>
    {
        public LoanFieldsValidator()
        {
            RuleFor(x => x.Name)
                .Must(value => !string.IsNullOrWhiteSpace(value))
                .WithMessage("'Name' must not be empty.")
                .MaximumLength(100);

            RuleFor(x => x.LoanTypeId).NotEmpty();

            RuleFor(x => x.TermUnit)
                .Must(value => LoanTermUnits.All.Contains(value))
                .WithMessage("'Term Unit' must be Years or Months.");

            RuleFor(x => x.TotalAmount).LessThanOrEqualTo(CreditCardRules.MaxAmount).When(x => x.TotalAmount != null);
            RuleFor(x => x.MonthlyAmortization).LessThanOrEqualTo(CreditCardRules.MaxAmount).When(x => x.MonthlyAmortization != null);

            RuleFor(x => x.TotalAmount).Custom((_, context) =>
            {
                var loan = context.InstanceToValidate;
                if (!LoanTermUnits.All.Contains(loan.TermUnit)) return;

                var (_, error) = LoanTerms.Resolve(loan.TotalAmount, loan.MonthlyAmortization, loan.TermValue, loan.TermUnit);
                if (error != null) context.AddFailure(error);
            });

            RuleFor(x => x.StartDate).NotEmpty();
            RuleFor(x => x.PaymentDueDay).InclusiveBetween(1, 31);
            RuleFor(x => x.PaymentMethod).MaximumLength(100);
            RuleFor(x => x.Notes).MaximumLength(1000);
        }
    }
}
