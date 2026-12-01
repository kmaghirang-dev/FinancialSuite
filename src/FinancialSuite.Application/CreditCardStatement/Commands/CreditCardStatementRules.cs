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
            RuleFor(x => x.PeriodEndDate).NotEmpty();

            RuleFor(x => x.StatementDate)
                .Must((statement, date) => date >= statement.PeriodEndDate)
                .WithMessage("The statement date must be on or after the cutoff date.")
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
        // One SOA per month: the period is named after the month the SOA was issued (StatementDate), and it always
        // starts the day after the previous SOA's cutoff, so periods can't overlap or leave gaps.
        public static void EnsureFits(Domain.Entities.CreditCard card, DateOnly statementDate, DateOnly periodEndDate, Guid? excludeStatementId)
        {
            if (periodEndDate <= card.InitialBalanceDate)
                throw new ConflictException($"The SOA cutoff must be after the card's starting balance date ({card.InitialBalanceDate:MMM d, yyyy}).");

            var others = card.Statements.Where(x => x.CreditCardStatementId != excludeStatementId).ToList();

            var sameCutoff = others.FirstOrDefault(x => x.PeriodEndDate == periodEndDate);
            if (sameCutoff != null)
                throw new ConflictException($"The {sameCutoff.StatementDate:MMMM yyyy} SOA already has the cutoff {periodEndDate:MMM d, yyyy}.");

            var sameMonth = others.FirstOrDefault(x => x.StatementDate.Year == statementDate.Year && x.StatementDate.Month == statementDate.Month);
            if (sameMonth != null)
                throw new ConflictException($"There is already an SOA for {statementDate:MMMM yyyy} (cutoff {sameMonth.PeriodEndDate:MMM d, yyyy}). Edit that one instead.");
        }

        // The day after the previous statement's cutoff (or the card's starting balance date).
        public static DateOnly PeriodStartFor(Domain.Entities.CreditCard card, DateOnly periodEndDate, Guid? excludeStatementId)
            => (card.Statements
                    .Where(x => x.CreditCardStatementId != excludeStatementId && x.PeriodEndDate < periodEndDate)
                    .Select(x => (DateOnly?)x.PeriodEndDate)
                    .Max() ?? card.InitialBalanceDate)
                .AddDays(1);
    }
}
