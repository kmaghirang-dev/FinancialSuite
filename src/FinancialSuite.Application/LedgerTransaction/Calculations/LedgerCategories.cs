using FinancialSuite.Domain.Constants;

namespace FinancialSuite.Application.LedgerTransaction.Calculations
{
    // Ledger categories are DropDownCategories named "Expense.<Name>" / "Income.<Name>"; their details are the subcategories.
    public static class LedgerCategories
    {
        public const string Manual = "Manual";
        public const string Recurring = "Recurring";
        public const string Loan = "Loan";
        public const string NoSubcategory = "(No subcategory)";

        // The transaction type a category belongs to, or null if it is not a ledger category.
        public static string? TypeOf(string? categoryValue)
        {
            if (categoryValue == null) return null;
            if (categoryValue.StartsWith(DropDownCategoryValues.ExpenseCategoryPrefix)) return LedgerTransactionTypes.Expense;
            if (categoryValue.StartsWith(DropDownCategoryValues.IncomeCategoryPrefix)) return LedgerTransactionTypes.Income;
            return null;
        }

        // "Expense.Food & Dining" -> "Food & Dining".
        public static string DisplayName(string? categoryValue)
        {
            if (string.IsNullOrEmpty(categoryValue)) return string.Empty;
            var dot = categoryValue.IndexOf('.');
            return dot >= 0 ? categoryValue[(dot + 1)..] : categoryValue;
        }

        // Manual; Recurring when a recurring payment generated (or is linked to) the row; Loan when it mirrors a loan payment.
        public static string Source(Domain.Entities.LedgerTransaction transaction)
            => transaction.LoanPaymentId != null ? Loan : transaction.ScheduledPaymentId != null ? Recurring : Manual;

        public const string LoanRowMessage = "This Money Out comes from a loan payment. Change or delete the payment in the Loan Tracker.";

        // Whether a payment method is offered for the given transaction type.
        public static bool PaymentMethodAllows(Domain.Entities.DropDownDetail paymentMethod, string transactionType)
            => transactionType == LedgerTransactionTypes.Income ? paymentMethod.ForMoneyIn : paymentMethod.ForMoneyOut;
    }
}
