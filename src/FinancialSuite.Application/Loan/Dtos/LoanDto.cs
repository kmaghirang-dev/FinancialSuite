using FinancialSuite.Application.Loan.Calculations;
using FinancialSuite.Application.LoanAdvanceAdjustment.Dtos;
using FinancialSuite.Application.LoanAdvanceDeduction.Dtos;
using FinancialSuite.Application.LoanPayment.Dtos;

namespace FinancialSuite.Application.Loan.Dtos
{
    public class LoanDto
    {
        public Guid LoanId { get; set; }
        public string Name { get; set; } = string.Empty;
        public Guid LoanTypeId { get; set; }
        public string LoanTypeName { get; set; } = string.Empty;
        public bool SupportsAutoDeduction { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal MonthlyAmortization { get; set; }
        public int TermMonths { get; set; }
        public string TermUnit { get; set; } = string.Empty;
        public DateOnly StartDate { get; set; }
        public int PaymentDueDay { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;

        // Calculated from the loan's payments and advance deductions.
        public string TermDisplay { get; set; } = string.Empty;
        public decimal FinalAmortization { get; set; }
        public DateOnly FirstDueDate { get; set; }
        public DateOnly LastDueDate { get; set; }
        // 0 = under 1 year, 1..9 = years, 10 = 10 years or more.
        public int DurationBracket { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal TotalApplied { get; set; }
        public decimal TotalAdvanceUsed { get; set; }
        public decimal TotalWithdrawn { get; set; }
        public decimal TotalDeposited { get; set; }
        public decimal AdvanceBalance { get; set; }
        public decimal RemainingBalance { get; set; }
        public int MonthsPaid { get; set; }
        public int RemainingMonths { get; set; }
        public decimal ProgressPercent { get; set; }
        public decimal AmountPaidPercent { get; set; }
        public int MonthsInAdvance { get; set; }
        public decimal AdvanceLeftover { get; set; }
        public decimal RequiredToDate { get; set; }
        public decimal AheadBehind { get; set; }
        public decimal OverdueAmount { get; set; }
        public int OverdueMonths { get; set; }
        public int? NextDuePeriod { get; set; }
        public DateOnly? NextDueDate { get; set; }
        public decimal? NextDueAmount { get; set; }
        public int NextUnpaidPeriod { get; set; }

        public string CreatedBy { get; set; } = string.Empty;
        public string DateCreated { get; set; } = string.Empty;
        public string UpdatedBy { get; set; } = string.Empty;
        public string DateUpdated { get; set; } = string.Empty;
        public bool IsActive { get; set; }

        public LoanDto WithLedger(Domain.Entities.Loan loan, LoanLedger ledger)
        {
            LoanTypeName = loan.LoanType?.DisplayValue ?? string.Empty;
            SupportsAutoDeduction = loan.LoanType?.SupportsAutoDeduction ?? false;
            TermDisplay = LoanTerms.TermDisplay(loan.TermMonths, loan.TermUnit);
            FinalAmortization = ledger.FinalAmortization;
            FirstDueDate = ledger.FirstDueDate;
            LastDueDate = ledger.LastDueDate;
            DurationBracket = ledger.DurationBracket;
            TotalPaid = ledger.TotalPaid;
            TotalApplied = ledger.TotalApplied;
            TotalAdvanceUsed = ledger.TotalAdvanceUsed;
            TotalWithdrawn = ledger.TotalWithdrawn;
            TotalDeposited = ledger.TotalDeposited;
            AdvanceBalance = ledger.AdvanceBalance;
            RemainingBalance = ledger.RemainingBalance;
            MonthsPaid = ledger.MonthsPaid;
            RemainingMonths = ledger.RemainingMonths;
            ProgressPercent = ledger.ProgressPercent;
            AmountPaidPercent = ledger.AmountPaidPercent;
            MonthsInAdvance = ledger.MonthsInAdvance;
            AdvanceLeftover = ledger.AdvanceLeftover;
            RequiredToDate = ledger.RequiredToDate;
            AheadBehind = ledger.AheadBehind;
            OverdueAmount = ledger.OverdueAmount;
            OverdueMonths = ledger.OverdueMonths;
            NextDuePeriod = ledger.NextDue?.PeriodNumber;
            NextDueDate = ledger.NextDue?.DueDate;
            NextDueAmount = ledger.NextDue?.StillDue;
            NextUnpaidPeriod = LoanLedgerCalculator.NextUnpaidPeriod(loan);
            return this;
        }
    }

    // The loan details page: the summary plus the monthly breakdown and both histories.
    public class LoanDetailDto : LoanDto
    {
        public IReadOnlyList<LoanPeriod> Periods { get; set; } = [];
        // Newest first.
        public List<LoanPaymentDto> Payments { get; set; } = [];
        public List<LoanAdvanceDeductionDto> AdvanceDeductions { get; set; } = [];
        // Newest first.
        public List<LoanAdvanceAdjustmentDto> AdvanceAdjustments { get; set; } = [];
    }
}
