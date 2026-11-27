namespace FinancialSuite.Application.LedgerTransaction.Dtos
{
    // Reports read actual ledger rows only. Recurring rows are ordinary rows, so each is counted once; recurring
    // schedules are never added in.
    public class LedgerReportDto
    {
        public int Year { get; set; }
        // Null = the whole year.
        public int? Month { get; set; }
        // The selected month (or year), and the one before it for comparison.
        public LedgerTotalsDto Period { get; set; } = new LedgerTotalsDto();
        public LedgerTotalsDto PreviousPeriod { get; set; } = new LedgerTotalsDto();
        // Jan..Dec of the selected year.
        public List<LedgerMonthDto> Months { get; set; } = new List<LedgerMonthDto>();
        // Breakdowns for the selected period.
        public List<LedgerBreakdownDto> ExpensesByCategory { get; set; } = new List<LedgerBreakdownDto>();
        public List<LedgerBreakdownDto> ExpensesByDetail { get; set; } = new List<LedgerBreakdownDto>();
        public List<LedgerBreakdownDto> ExpensesByPaymentMethod { get; set; } = new List<LedgerBreakdownDto>();
        public List<LedgerBreakdownDto> IncomeByCategory { get; set; } = new List<LedgerBreakdownDto>();
        public List<LedgerBreakdownDto> IncomeByDetail { get; set; } = new List<LedgerBreakdownDto>();
        public List<LedgerBreakdownDto> IncomeByPaymentMethod { get; set; } = new List<LedgerBreakdownDto>();
    }

    public class LedgerTotalsDto
    {
        public decimal TotalIncome { get; set; }
        public decimal TotalExpenses { get; set; }
        // TotalIncome - TotalExpenses.
        public decimal NetCashFlow { get; set; }
        // Parts of TotalExpenses / TotalIncome that came from recurring payments.
        public decimal RecurringExpenses { get; set; }
        public decimal RecurringIncome { get; set; }
    }

    public class LedgerMonthDto : LedgerTotalsDto
    {
        public int Month { get; set; }
    }

    public class LedgerBreakdownDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        // For details: the category they belong to.
        public string CategoryName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public int Count { get; set; }
    }
}
