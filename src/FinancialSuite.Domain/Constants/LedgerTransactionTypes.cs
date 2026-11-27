namespace FinancialSuite.Domain.Constants
{
    // Income = Money In, Expense = Money Out.
    public static class LedgerTransactionTypes
    {
        public const string Income = "Income";
        public const string Expense = "Expense";

        public static readonly string[] All = [Income, Expense];
    }

    public static class FrequencyUnits
    {
        public const string Day = "Day";
        public const string Week = "Week";
        public const string Month = "Month";
        public const string Year = "Year";

        public static readonly string[] All = [Day, Week, Month, Year];
    }
}
