using FinancialSuite.Domain.Constants;

namespace FinancialSuite.Application.LedgerTransaction.Calculations
{
    // Ledger row helpers. Categories themselves are a tree; see LedgerCategoryTree.
    public static class LedgerCategories
    {
        public const string Manual = "Manual";
        public const string Recurring = "Recurring";
        public const string Loan = "Loan";
        public const string Installment = "Installment";
        public const string NoSubcategory = "(No subcategory)";

        // Manual; Recurring when a recurring payment generated (or is linked to) the row; Loan when it mirrors a loan
        // payment; Installment when it is one month of an installment.
        public static string Source(Domain.Entities.LedgerTransaction transaction)
            => transaction.LoanPaymentId != null ? Loan
                : transaction.LedgerInstallmentId != null ? Installment
                : transaction.ScheduledPaymentId != null ? Recurring
                : Manual;

        public const string LoanRowMessage = "This Money Out comes from a loan payment. Change or delete the payment in the Loan Tracker.";

        // Whether a payment method is offered for the given transaction type.
        public static bool PaymentMethodAllows(Domain.Entities.DropDownDetail paymentMethod, string transactionType)
            => transactionType == LedgerTransactionTypes.Income ? paymentMethod.ForMoneyIn : paymentMethod.ForMoneyOut;
    }
}
