using FinancialSuite.Application.LedgerTransaction.Calculations;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LedgerTransaction.Commands
{
    // Checks the dropdown references used by ledger rows and recurring payments.
    public static class LedgerLookup
    {
        // The category is a node of the ledger category tree under the type's root (Money In / Money Out). It must have
        // no active children: a category with subcategories needs one of them chosen, at any depth.
        public static async Task<DropDownDetail> GetCategoryAsync(ILedgerTransactionRepository repository, Guid transactionCategoryId, string transactionType)
        {
            var node = await repository.GetCategoryNodeAsync(transactionCategoryId);
            var type = LedgerCategoryTree.TypeOf(node);
            if (node == null || node.DropDownCategory?.Value != DropDownCategoryValues.TransactionCategory || type == null)
                throw new NotFoundException("LedgerCategory", transactionCategoryId.ToString());

            var path = LedgerCategoryTree.Path(node);
            if (type != transactionType)
                throw new ConflictException($"'{path}' is a {(type == LedgerTransactionTypes.Income ? "money in" : "money out")} category.");

            if (LedgerCategoryTree.HasActiveChildren(node))
                throw new ConflictException($"Select a subcategory under '{path}'.");

            return node;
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
