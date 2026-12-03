using FluentValidation;
using FinancialSuite.Application.CreditCard.Commands;
using FinancialSuite.Application.LedgerTransaction.Commands;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LedgerInstallment.Commands
{
    // The installment fields shared by the create and update commands (amounts are set on create, then per month).
    public interface ILedgerInstallmentFields
    {
        string TransactionType { get; }
        string Name { get; }
        Guid TransactionCategoryId { get; }
        Guid PaymentMethodId { get; }
        DateOnly FirstDueDate { get; }
        int TermMonths { get; }
        string? Remarks { get; }
    }

    public static class LedgerInstallmentRules
    {
        public const int MaxTermMonths = 120;
        public const string RowMessage = "This is one month of an installment. Change it from the installment (Installments page or the installment's months).";
    }

    public class LedgerInstallmentFieldsValidator : AbstractValidator<ILedgerInstallmentFields>
    {
        public LedgerInstallmentFieldsValidator()
        {
            RuleFor(x => x.TransactionType)
                .Must(value => LedgerTransactionTypes.All.Contains(value))
                .WithMessage("'Transaction Type' must be Income or Expense.");

            RuleFor(x => x.Name)
                .Must(value => !string.IsNullOrWhiteSpace(value))
                .WithMessage("'Name' must not be empty.")
                .MaximumLength(200);

            RuleFor(x => x.TransactionCategoryId).NotEmpty().WithMessage("'Category' must not be empty.");
            RuleFor(x => x.PaymentMethodId).NotEmpty().WithMessage("'Payment Method' must not be empty.");
            RuleFor(x => x.FirstDueDate).NotEmpty();
            RuleFor(x => x.TermMonths).InclusiveBetween(1, LedgerInstallmentRules.MaxTermMonths);
            RuleFor(x => x.Remarks).MaximumLength(1000);
        }
    }

    public static class LedgerInstallmentAmountRules
    {
        public static IRuleBuilderOptions<T, decimal> ValidAmount<T>(this IRuleBuilder<T, decimal> rule)
            => rule.GreaterThan(0).LessThanOrEqualTo(CreditCardRules.MaxAmount);
    }

    internal static class LedgerInstallmentLookups
    {
        // Same category and payment method rules as a transaction.
        public static async Task<(DropDownDetail Category, DropDownDetail PaymentMethod)> CheckAsync(
            ILedgerInstallmentFields fields, ILedgerTransactionRepository ledgerRepository)
        {
            var category = await LedgerLookup.GetCategoryAsync(ledgerRepository, fields.TransactionCategoryId, fields.TransactionType);
            var paymentMethod = await LedgerLookup.GetPaymentMethodAsync(ledgerRepository, fields.PaymentMethodId, fields.TransactionType);
            return (category, paymentMethod);
        }

        public static void ApplyFields(Domain.Entities.LedgerInstallment installment, ILedgerInstallmentFields fields, DropDownDetail category, DropDownDetail paymentMethod)
        {
            installment.TransactionType = fields.TransactionType;
            installment.Name = fields.Name.Trim();
            installment.TransactionCategoryId = category.DropDownDetailId;
            installment.TransactionCategory = category;
            installment.PaymentMethodId = paymentMethod.DropDownDetailId;
            installment.PaymentMethod = paymentMethod;
            installment.FirstDueDate = fields.FirstDueDate;
            installment.TermMonths = fields.TermMonths;
            installment.Remarks = (fields.Remarks ?? string.Empty).Trim();
        }
    }
}
