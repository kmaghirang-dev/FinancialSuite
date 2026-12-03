namespace FinancialSuite.Domain.Constants
{
    public static class DropDownCategoryValues
    {
        public const string LoanType = "LoanType";
        public const string PaymentMethod = "PaymentMethod";
        // Money In / Money Out: the roots of the ledger category tree.
        public const string TransactionType = "TransactionType";
        // Every ledger category at any depth. A top-level category's parent is a TransactionType value; a deeper one's
        // parent is another TransactionCategory value (DropDownDetail.ParentDropDownDetailId).
        public const string TransactionCategory = "TransactionCategory";

        // Legacy: before the category tree, each ledger category was its own list named "Expense.<Name>" / "Income.<Name>".
        // Those lists are kept (inactive) only because the legacy CategoryId columns still reference them.
        public const string ExpenseCategoryPrefix = "Expense.";
        public const string IncomeCategoryPrefix = "Income.";

        // Looked up by Value, so they cannot be renamed, disabled or deleted from the dropdown admin.
        public static readonly string[] SystemCategories = [LoanType, PaymentMethod, TransactionType, TransactionCategory];

        // Their values are managed from Ledger > Categories (the tree), never from the generic dropdown admin.
        public static readonly string[] TreeCategories = [TransactionType, TransactionCategory];

        public static bool IsLegacyLedgerCategory(string? value)
            => value != null && (value.StartsWith(ExpenseCategoryPrefix) || value.StartsWith(IncomeCategoryPrefix));
    }

    // Codes of the TransactionType values; each maps to a LedgerTransactionTypes value.
    public static class TransactionTypeCodes
    {
        public const string MoneyIn = "MONEY_IN";
        public const string MoneyOut = "MONEY_OUT";

        public static string? ToTransactionType(string? code) => code switch
        {
            MoneyIn => LedgerTransactionTypes.Income,
            MoneyOut => LedgerTransactionTypes.Expense,
            _ => null
        };

        public static string ToCode(string transactionType)
            => transactionType == LedgerTransactionTypes.Income ? MoneyIn : MoneyOut;
    }
}
