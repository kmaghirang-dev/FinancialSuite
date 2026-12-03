using FluentValidation;
using FinancialSuite.Application.CreditCard.Commands;
using FinancialSuite.Application.LedgerTransaction.Commands;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.SavedTransaction.Commands
{
    // The editable saved transaction fields, shared by the create and update commands.
    public interface ISavedTransactionFields
    {
        string TransactionType { get; }
        string Name { get; }
        string? Description { get; }
        // Default amount; null when it changes every time.
        decimal? Amount { get; }
        Guid TransactionCategoryId { get; }
        Guid? PaymentMethodId { get; }
        // Day of the month it is due; null when it is not expected every month.
        int? DueDay { get; }
        string? Remarks { get; }
    }

    public class SavedTransactionFieldsValidator : AbstractValidator<ISavedTransactionFields>
    {
        public SavedTransactionFieldsValidator()
        {
            RuleFor(x => x.TransactionType)
                .Must(value => LedgerTransactionTypes.All.Contains(value))
                .WithMessage("'Transaction Type' must be Income or Expense.");

            RuleFor(x => x.Name)
                .Must(value => !string.IsNullOrWhiteSpace(value))
                .WithMessage("'Name' must not be empty.")
                .MaximumLength(100);

            RuleFor(x => x.Description).MaximumLength(200);

            RuleFor(x => x.Amount)
                .GreaterThan(0)
                .LessThanOrEqualTo(CreditCardRules.MaxAmount)
                .When(x => x.Amount != null);

            RuleFor(x => x.TransactionCategoryId).NotEmpty().WithMessage("'Category' must not be empty.");
            RuleFor(x => x.DueDay).InclusiveBetween(1, 31).When(x => x.DueDay != null);
            RuleFor(x => x.Remarks).MaximumLength(1000);
        }
    }

    internal static class SavedTransactionRules
    {
        // Same category and payment method rules as a transaction, plus a name that is unique per user and type.
        public static async Task<(DropDownDetail Category, DropDownDetail? PaymentMethod)> CheckAsync(
            ISavedTransactionFields fields, ISavedTransactionRepository repository, ILedgerTransactionRepository ledgerRepository, Guid? exceptId)
        {
            var category = await LedgerLookup.GetCategoryAsync(ledgerRepository, fields.TransactionCategoryId, fields.TransactionType);
            var paymentMethod = fields.PaymentMethodId is { } paymentMethodId
                ? await LedgerLookup.GetPaymentMethodAsync(ledgerRepository, paymentMethodId, fields.TransactionType)
                : null;

            var name = fields.Name.Trim();
            if (await repository.NameExistsAsync(fields.TransactionType, name, exceptId))
                throw new ConflictException($"A saved transaction named '{name}' already exists.");

            return (category, paymentMethod);
        }
    }
}
