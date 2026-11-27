using FluentValidation;
using FinancialSuite.Application.CreditCard.Commands;

namespace FinancialSuite.Application.CreditCardInstallmentPlan.Commands
{
    // The editable installment plan fields, shared by the create and update commands.
    public interface ICreditCardInstallmentPlanFields
    {
        Guid CreditCardId { get; }
        DateOnly ConversionDate { get; }
        decimal ConvertedAmount { get; }
        int TermMonths { get; }
        decimal MonthlyAmortization { get; }
        decimal ProcessingFee { get; }
        DateOnly FirstBillingDate { get; }
        DateOnly? PreTerminationDate { get; }
        string? Reference { get; }
        string? Notes { get; }
    }

    public static class CreditCardInstallmentPlanRules
    {
        public const int MaxTermMonths = 120;
    }

    public class CreditCardInstallmentPlanFieldsValidator : AbstractValidator<ICreditCardInstallmentPlanFields>
    {
        public CreditCardInstallmentPlanFieldsValidator()
        {
            RuleFor(x => x.CreditCardId).NotEmpty();

            RuleFor(x => x.ConversionDate)
                .NotEmpty()
                .Must(date => date <= DateOnly.FromDateTime(DateTime.Today))
                .WithMessage("The conversion date cannot be in the future.");

            RuleFor(x => x.ConvertedAmount)
                .GreaterThan(0)
                .LessThanOrEqualTo(CreditCardRules.MaxAmount);

            RuleFor(x => x.TermMonths).InclusiveBetween(1, CreditCardInstallmentPlanRules.MaxTermMonths);

            RuleFor(x => x.MonthlyAmortization)
                .GreaterThan(0)
                .LessThanOrEqualTo(CreditCardRules.MaxAmount);

            // Every charge carries its share of the principal, so the charges must at least repay it.
            RuleFor(x => x.MonthlyAmortization)
                .Must((plan, amortization) => amortization * plan.TermMonths >= plan.ConvertedAmount)
                .When(x => x.TermMonths > 0 && x.MonthlyAmortization > 0)
                .WithMessage("The monthly amortization times the term must be at least the converted amount.");

            RuleFor(x => x.ProcessingFee).InclusiveBetween(0, CreditCardRules.MaxAmount);

            RuleFor(x => x.FirstBillingDate)
                .NotEmpty()
                .Must((plan, date) => date >= plan.ConversionDate)
                .WithMessage("The first billing date must be on or after the conversion date.");

            RuleFor(x => x.PreTerminationDate)
                .Must((plan, date) => date >= plan.ConversionDate)
                .WithMessage("The pre-termination date must be on or after the conversion date.")
                .Must(date => date <= DateOnly.FromDateTime(DateTime.Today))
                .WithMessage("The pre-termination date cannot be in the future.")
                .When(x => x.PreTerminationDate != null);

            RuleFor(x => x.Reference).MaximumLength(100);
            RuleFor(x => x.Notes).MaximumLength(1000);
        }
    }
}
