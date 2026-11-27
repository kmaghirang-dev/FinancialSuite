namespace FinancialSuite.Domain.Constants
{
    public static class LoanStatuses
    {
        public const string Active = "Active";
        public const string FullyPaid = "FullyPaid";
        public const string Inactive = "Inactive";

        public static readonly string[] All = [Active, FullyPaid, Inactive];
    }

    public static class LoanTermUnits
    {
        public const string Years = "Years";
        public const string Months = "Months";

        public static readonly string[] All = [Years, Months];
    }

    public static class LoanAdjustmentTypes
    {
        public const string Withdrawal = "Withdrawal";
        public const string Deposit = "Deposit";

        public static readonly string[] All = [Withdrawal, Deposit];
    }
}
