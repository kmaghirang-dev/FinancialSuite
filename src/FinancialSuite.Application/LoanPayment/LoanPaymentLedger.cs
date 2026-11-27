using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LoanPayment
{
    // Every loan payment (cash actually paid) is mirrored as one Money Out row under Loans & Debt > Loan Payment, so
    // loan payments show up in Money Out without being entered twice. Advance deductions are not mirrored: no new money
    // leaves the account, the overpayment was already counted when it was paid.
    public static class LoanPaymentLedger
    {
        public const string CategoryValue = DropDownCategoryValues.ExpenseCategoryPrefix + "Loans & Debt";
        public const string SubcategoryCode = "LOAN_PAYMENT";
        private const string BankTransfer = "Bank Transfer";
        private const string Other = "Other";

        public sealed record Lookups(Guid CategoryId, Guid? SubcategoryId, IReadOnlyList<DropDownDetail> PaymentMethods);

        // Null when the ledger dropdowns are not seeded yet; the daily sync adds the rows later.
        public static async Task<Lookups?> GetLookupsAsync(ILedgerTransactionRepository repository)
        {
            var category = await repository.GetDropDownCategoryByValueAsync(CategoryValue);
            var paymentMethods = await repository.GetDropDownCategoryByValueAsync(DropDownCategoryValues.PaymentMethod);
            if (category == null || paymentMethods == null) return null;

            var subcategory = category.DropDownDetails?.FirstOrDefault(x => x.Code == SubcategoryCode);
            var methods = (paymentMethods.DropDownDetails ?? new List<DropDownDetail>()).Where(x => x.ForMoneyOut).ToList();
            return methods.Count == 0 ? null : new Lookups(category.DropDownCategoryId, subcategory?.DropDownDetailId, methods);
        }

        // The loan's payment method is free text: a method whose name appears in it wins ("GCash"), auto-debit and bank
        // wording mean Bank Transfer, anything else is Other.
        public static Guid PaymentMethodFor(string? loanPaymentMethod, IReadOnlyList<DropDownDetail> methods)
        {
            var text = (loanPaymentMethod ?? string.Empty).Trim();
            DropDownDetail? Named(string name) => methods.FirstOrDefault(x => string.Equals(x.DisplayValue, name, StringComparison.OrdinalIgnoreCase));

            var match = methods
                .OrderByDescending(x => x.DisplayValue.Length)
                .FirstOrDefault(x => text.Contains(x.DisplayValue, StringComparison.OrdinalIgnoreCase));
            if (match != null) return match.DropDownDetailId;

            if (text.Contains("debit", StringComparison.OrdinalIgnoreCase) || text.Contains("bank", StringComparison.OrdinalIgnoreCase))
                match = Named(BankTransfer);

            return (match ?? Named(Other) ?? methods[0]).DropDownDetailId;
        }

        // Copies the payment onto the row. Returns true when anything changed.
        public static bool Apply(Domain.Entities.LedgerTransaction row, Domain.Entities.LoanPayment payment, Domain.Entities.Loan loan, Lookups lookups)
        {
            var description = $"{loan.Name} payment";
            var remarks = string.IsNullOrWhiteSpace(payment.ReferenceNumber)
                ? $"Month {payment.PeriodNumber}"
                : $"Month {payment.PeriodNumber} · Ref {payment.ReferenceNumber}";
            var paymentMethodId = PaymentMethodFor(loan.PaymentMethod, lookups.PaymentMethods);

            var changed = row.TransactionType != LedgerTransactionTypes.Expense ||
                          row.TransactionDate != payment.PaymentDate ||
                          row.Amount != payment.Amount ||
                          row.Description != description ||
                          row.Remarks != remarks ||
                          row.CategoryId != lookups.CategoryId ||
                          row.CategoryDetailId != lookups.SubcategoryId ||
                          row.PaymentMethodId != paymentMethodId;
            if (!changed) return false;

            row.TransactionType = LedgerTransactionTypes.Expense;
            row.TransactionDate = payment.PaymentDate;
            row.Amount = payment.Amount;
            row.Description = description;
            row.Remarks = remarks;
            row.CategoryId = lookups.CategoryId;
            row.CategoryDetailId = lookups.SubcategoryId;
            row.PaymentMethodId = paymentMethodId;
            row.DateUpdated = DateTime.Now;
            return true;
        }

        public static Domain.Entities.LedgerTransaction NewRow(Domain.Entities.LoanPayment payment, Domain.Entities.Loan loan, Lookups lookups, string actor)
        {
            var now = DateTime.Now;
            var row = new Domain.Entities.LedgerTransaction
            {
                LoanPaymentId = payment.LoanPaymentId,
                // Owned by the payment's owner, also when the daily sync (a system operation) creates it.
                CreatedBy = payment.CreatedBy,
                DateCreated = now,
                UpdatedBy = actor
            };
            Apply(row, payment, loan, lookups);
            return row;
        }

        // Adds or updates the payment's Money Out row; the caller saves.
        public static async Task SyncAsync(ILedgerTransactionRepository repository, Domain.Entities.LoanPayment payment, Domain.Entities.Loan loan, string actor)
        {
            var lookups = await GetLookupsAsync(repository);
            if (lookups == null) return;

            var row = await repository.GetByLoanPaymentIdAsync(payment.LoanPaymentId);
            if (row == null)
            {
                repository.Add(NewRow(payment, loan, lookups, actor));
                return;
            }

            if (Apply(row, payment, loan, lookups)) row.UpdatedBy = actor;
        }

        // Removes the payment's Money Out row, if any; the caller saves.
        public static async Task RemoveAsync(ILedgerTransactionRepository repository, Guid loanPaymentId)
        {
            var row = await repository.GetByLoanPaymentIdAsync(loanPaymentId);
            if (row != null) repository.Remove(row);
        }
    }
}
