namespace FinancialSuite.Domain.Constants
{
    public static class DropDownCategoryValues
    {
        public const string MediaType = "MediaType";
        public const string MediaStatus = "MediaStatus";
        public const string LoanType = "LoanType";
        public const string PaymentMethod = "PaymentMethod";
        // Ledger categories are one DropDownCategory each, named with a prefix ("Expense.Bills", "Income.Salary");
        // their details are the specific items (Electricity, Monthly Salary).
        public const string ExpenseCategoryPrefix = "Expense.";
        public const string IncomeCategoryPrefix = "Income.";
    }
}
