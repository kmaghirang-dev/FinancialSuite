namespace FinancialSuite.Application.Loan.Dtos
{
    public class LoanOverviewDto
    {
        public LoanSummaryDto Summary { get; set; } = new();
        public List<LoanDto> Loans { get; set; } = [];
        public LoanMonthDto Month { get; set; } = new();
    }

    // Across the loans that are not archived.
    public class LoanSummaryDto
    {
        public int LoanCount { get; set; }
        public int ActiveCount { get; set; }
        public int FullyPaidCount { get; set; }
        public int InactiveCount { get; set; }
        public decimal TotalBorrowed { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal TotalRemaining { get; set; }
        // Monthly amortization of the active loans.
        public decimal MonthlyObligation { get; set; }
        public decimal TotalAdvanceBalance { get; set; }
        public decimal TotalOverdue { get; set; }
        public int BehindCount { get; set; }
    }

    // Every loan month due in the selected calendar month, with how it was covered.
    public class LoanMonthDto
    {
        // "yyyy-MM"
        public string Month { get; set; } = string.Empty;
        public decimal TotalRequired { get; set; }
        public decimal TotalCashPaid { get; set; }
        public decimal TotalAdvanceUsed { get; set; }
        public decimal TotalStillDue { get; set; }
        public List<LoanMonthRowDto> Rows { get; set; } = [];
    }

    public class LoanMonthRowDto
    {
        public Guid LoanId { get; set; }
        public string LoanName { get; set; } = string.Empty;
        public int DurationBracket { get; set; }
        public int PeriodNumber { get; set; }
        public int TermMonths { get; set; }
        public DateOnly DueDate { get; set; }
        public decimal Required { get; set; }
        public decimal CashPaid { get; set; }
        public decimal AdvanceUsed { get; set; }
        public decimal? Difference { get; set; }
        public decimal StillDue { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
