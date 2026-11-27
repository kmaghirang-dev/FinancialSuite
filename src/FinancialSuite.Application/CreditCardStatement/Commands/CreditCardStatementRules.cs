using FluentValidation;
using FinancialSuite.Application.CreditCard.Commands;
using FinancialSuite.Domain.Exceptions;

namespace FinancialSuite.Application.CreditCardStatement.Commands
{
    // The editable statement fields, shared by the create and update commands.
    public interface ICreditCardStatementFields
    {
        Guid CreditCardId { get; }
        DateOnly StatementDate { get; }
        DateOnly PeriodStartDate { get; }
        DateOnly PeriodEndDate { get; }
        decimal ClosingBalance { get; }
        decimal? Purchases { get; }
        decimal? InterestCharges { get; }
        decimal? Fees { get; }
        decimal? RefundsAndCredits { get; }
        decimal? OtherAdjustments { get; }
        string? Notes { get; }
    }

    public class CreditCardStatementFieldsValidator : AbstractValidator<ICreditCardStatementFields>
    {
        public CreditCardStatementFieldsValidator()
        {
            RuleFor(x => x.CreditCardId).NotEmpty();
            RuleFor(x => x.StatementDate).NotEmpty();
            RuleFor(x => x.PeriodStartDate).NotEmpty();
            RuleFor(x => x.PeriodEndDate).NotEmpty();

            RuleFor(x => x.PeriodEndDate)
                .Must((statement, end) => end >= statement.PeriodStartDate)
                .WithMessage("The period end date must be on or after the period start date.");

            RuleFor(x => x.StatementDate)
                .Must((statement, date) => date >= statement.PeriodEndDate)
                .WithMessage("The statement date must be on or after the period end date.")
                .Must(date => date <= DateOnly.FromDateTime(DateTime.Today))
                .WithMessage("The statement date cannot be in the future.");

            // Negative = a credit balance (overpaid).
            RuleFor(x => x.ClosingBalance)
                .InclusiveBetween(-CreditCardRules.MaxAmount, CreditCardRules.MaxAmount);

            // Breakdown amounts are entered as positive numbers; only other adjustments may go either way.
            RuleFor(x => x.Purchases).InclusiveBetween(0, CreditCardRules.MaxAmount).When(x => x.Purchases != null);
            RuleFor(x => x.InterestCharges).InclusiveBetween(0, CreditCardRules.MaxAmount).When(x => x.InterestCharges != null);
            RuleFor(x => x.Fees).InclusiveBetween(0, CreditCardRules.MaxAmount).When(x => x.Fees != null);
            RuleFor(x => x.RefundsAndCredits).InclusiveBetween(0, CreditCardRules.MaxAmount).When(x => x.RefundsAndCredits != null);
            RuleFor(x => x.OtherAdjustments).InclusiveBetween(-CreditCardRules.MaxAmount, CreditCardRules.MaxAmount).When(x => x.OtherAdjustments != null);

            RuleFor(x => x.Notes).MaximumLength(1000);
        }
    }

    public static class CreditCardStatementRules
    {
        // Rules that need the card's other statements. excludeStatementId is the statement being edited.
        public static void EnsureFits(Domain.Entities.CreditCard card, DateOnly periodStartDate, DateOnly periodEndDate, Guid? excludeStatementId)
        {
            if (periodEndDate <= card.InitialBalanceDate)
                throw new ConflictException($"The statement period must end after the card's initial balance date ({card.InitialBalanceDate:MMM d, yyyy}).");

            var overlapping = card.Statements
                .Where(x => x.CreditCardStatementId != excludeStatementId)
                .OrderBy(x => x.PeriodEndDate)
                .FirstOrDefault(x => periodStartDate <= x.PeriodEndDate && x.PeriodStartDate <= periodEndDate);

            if (overlapping != null)
                throw new ConflictException($"This period overlaps the statement for {overlapping.PeriodStartDate:MMM d, yyyy} – {overlapping.PeriodEndDate:MMM d, yyyy}.");
        }
    }
}
