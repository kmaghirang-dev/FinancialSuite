using FluentValidation;
using FinancialSuite.Application.CreditCard.Commands;
using FinancialSuite.Domain.Exceptions;

namespace FinancialSuite.Application.CreditCardPayment.Commands
{
    // The editable payment fields, shared by the create and update commands.
    public interface ICreditCardPaymentFields
    {
        Guid CreditCardId { get; }
        DateOnly PaymentDate { get; }
        decimal Amount { get; }
        string? PaymentReference { get; }
        string? Notes { get; }
        // The SOA the payment settles; display only, never changes which period the payment counts toward.
        Guid? PaysStatementId { get; }
    }

    public static class CreditCardPaymentRules
    {
        // A payment can settle a statement of its own card whose cutoff is before the payment: a payment on or before
        // the cutoff is already inside that statement's balance.
        public static void EnsureCanPay(Domain.Entities.CreditCardStatement? statement, Guid creditCardId, DateOnly paymentDate)
        {
            if (statement == null || statement.CreditCardId != creditCardId)
                throw new ConflictException("The statement this payment pays for must be one of the same card's statements.");

            if (statement.PeriodEndDate >= paymentDate)
                throw new ConflictException($"A payment on {paymentDate:MMM d, yyyy} cannot pay the statement with cutoff {statement.PeriodEndDate:MMM d, yyyy}: it is already in that statement's balance. Pick an earlier statement.");
        }
    }

    public class CreditCardPaymentFieldsValidator : AbstractValidator<ICreditCardPaymentFields>
    {
        public CreditCardPaymentFieldsValidator()
        {
            RuleFor(x => x.CreditCardId).NotEmpty();

            RuleFor(x => x.PaymentDate)
                .NotEmpty()
                .Must(date => date <= DateOnly.FromDateTime(DateTime.Today))
                .WithMessage("The payment date cannot be in the future.");

            RuleFor(x => x.Amount)
                .GreaterThan(0)
                .LessThanOrEqualTo(CreditCardRules.MaxAmount);

            RuleFor(x => x.PaymentReference).MaximumLength(100);
            RuleFor(x => x.Notes).MaximumLength(1000);
        }
    }
}
