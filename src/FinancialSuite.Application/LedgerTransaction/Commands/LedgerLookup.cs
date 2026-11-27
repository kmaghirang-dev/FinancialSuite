using FinancialSuite.Application.LedgerTransaction.Calculations;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LedgerTransaction.Commands
{
    // Checks the dropdown references used by ledger rows and recurring payments.
    internal static class LedgerLookup
    {
        // The category must be an "Expense.*" or "Income.*" category matching the type. A subcategory is required when
        // the category has active subcategories, and must belong to it.
        public static async Task<(Domain.Entities.DropDownCategory Category, DropDownDetail? Subcategory)> GetCategoryAsync(
            ILedgerTransactionRepository repository, Guid categoryId, Guid? subcategoryId, string transactionType)
        {
            var category = await repository.GetDropDownCategoryAsync(categoryId);
            var type = LedgerCategories.TypeOf(category?.Value);
            if (category == null || type == null)
                throw new NotFoundException("LedgerCategory", categoryId.ToString());

            var name = LedgerCategories.DisplayName(category.Value);
            if (type != transactionType)
                throw new ConflictException($"'{name}' is a {(type == LedgerTransactionTypes.Income ? "money in" : "money out")} category.");

            var subcategories = category.DropDownDetails ?? new List<DropDownDetail>();
            if (subcategoryId == null)
            {
                if (subcategories.Any(x => x.IsActive))
                    throw new ConflictException($"Select a subcategory for '{name}'.");
                return (category, null);
            }

            var subcategory = subcategories.FirstOrDefault(x => x.DropDownDetailId == subcategoryId) ??
                              throw new NotFoundException("LedgerSubcategory", subcategoryId.Value.ToString());
            return (category, subcategory);
        }

        // The method must be in the PaymentMethod list and enabled for the type.
        public static async Task<DropDownDetail> GetPaymentMethodAsync(ILedgerTransactionRepository repository, Guid paymentMethodId, string transactionType)
        {
            var detail = await repository.GetDropDownDetailAsync(paymentMethodId);
            if (detail == null || detail.DropDownCategory?.Value != DropDownCategoryValues.PaymentMethod)
                throw new NotFoundException("PaymentMethod", paymentMethodId.ToString());
            if (!LedgerCategories.PaymentMethodAllows(detail, transactionType))
                throw new ConflictException($"'{detail.DisplayValue}' is not used for {(transactionType == LedgerTransactionTypes.Income ? "money in" : "money out")}.");
            return detail;
        }

        public static async Task CheckExternalReferenceAsync(ILedgerTransactionRepository repository, string? externalReference, Guid? exceptId)
        {
            var value = (externalReference ?? string.Empty).Trim();
            if (value.Length == 0) return;
            if (await repository.ExternalReferenceExistsAsync(value, exceptId))
                throw new ConflictException($"A transaction with reference '{value}' already exists.");
        }
    }
}
