using FinancialSuite.Application.CreditCard.Calculations;

namespace FinancialSuite.Application.CreditCard.Dtos
{
    public class CreditCardOverviewDto
    {
        public DateOnly? From { get; set; }
        public DateOnly? To { get; set; }
        public CreditCardSummaryDto Summary { get; set; } = new();
        public List<CreditCardLedgerDto> Cards { get; set; } = [];
        public List<CreditCardBalancePointDto> BalanceTrend { get; set; } = [];
        // Completed statement periods grouped by the month of their cutoff.
        public List<CreditCardPeriodTotalDto> PeriodTotals { get; set; } = [];
    }

    public class CreditCardSummaryDto
    {
        public int CardCount { get; set; }
        // Latest statement balances minus payments and conversions since (plus installment charges since), across the
        // cards shown. Not limited by the date range.
        public decimal TotalOutstanding { get; set; }
        // Installment principal not yet charged to the SOA. Not limited by the date range.
        public decimal TotalInstallmentBalance { get; set; }
        // TotalOutstanding + TotalInstallmentBalance: what is actually owed.
        public decimal TotalDebt { get; set; }
        // Installment principal, interest and fees still to be charged.
        public decimal RemainingInstallmentObligation { get; set; }
        // Payments dated within the range.
        public decimal TotalPayments { get; set; }
        public int PaymentCount { get; set; }
        // Completed statement periods whose cutoff falls within the range.
        public decimal EstimatedNetActivity { get; set; }
        public int CompletedPeriodCount { get; set; }
        // Bank SOA difference over those periods.
        public decimal NetDebtMovement { get; set; }
        // Installment conversions dated within the range (reclassified, not paid).
        public decimal InstallmentConversions { get; set; }
        public int InstallmentConversionCount { get; set; }
        // Change in total debt over those periods; DebtStatus comes from this.
        public decimal AdjustedDebtMovement { get; set; }
        public string DebtStatus { get; set; } = string.Empty;
        // Overall progress since each card's initial balance, in total debt (installment balance included).
        // Not limited by the date range.
        public decimal InitialTotalBalance { get; set; }
        public decimal DebtReduction { get; set; }
        public decimal? DebtReductionPercent { get; set; }
    }

    public class CreditCardLedgerDto
    {
        public Guid CreditCardId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Nickname { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public decimal? CreditLimit { get; set; }
        public decimal? AvailableCredit { get; set; }
        public bool IsActive { get; set; }
        public decimal InitialBalance { get; set; }
        public DateOnly InitialBalanceDate { get; set; }
        // Initial balance plus the unbilled principal of plans converted before it.
        public decimal InitialTotalDebt { get; set; }
        // Payments that settle the initial balance (display only).
        public decimal PaidTowardInitialBalance { get; set; }
        public decimal ConvertedFromInitialBalance { get; set; }
        public decimal CurrentOutstanding { get; set; }
        public decimal InstallmentBalance { get; set; }
        public decimal TotalDebt { get; set; }
        public decimal RemainingInstallmentObligation { get; set; }
        public decimal LatestStatementBalance { get; set; }
        public DateOnly? LatestStatementDate { get; set; }
        public int StatementCount { get; set; }
        public decimal DebtReduction { get; set; }
        public decimal? DebtReductionPercent { get; set; }
        // Oldest first.
        public IReadOnlyList<StatementPeriod> Periods { get; set; } = [];
        public OpenPeriod? OpenPeriod { get; set; }
    }

    public class CreditCardBalancePointDto
    {
        // "yyyy-MM"
        public string Month { get; set; } = string.Empty;
        public DateOnly Date { get; set; }
        // Card (SOA) balance.
        public decimal Balance { get; set; }
        public decimal InstallmentBalance { get; set; }
        public decimal TotalDebt { get; set; }
        // True for today's outstanding balance; other points are month-end statement balances.
        public bool IsCurrent { get; set; }
    }

    public class CreditCardPeriodTotalDto
    {
        // "yyyy-MM"
        public string Month { get; set; } = string.Empty;
        public int PeriodCount { get; set; }
        public decimal TotalPayments { get; set; }
        public decimal EstimatedNetActivity { get; set; }
        // Bank SOA difference.
        public decimal NetDebtMovement { get; set; }
        // Sum of the purchases entered on statement breakdowns; null when no statement in the month has one.
        public decimal? Purchases { get; set; }
        public decimal InstallmentConversions { get; set; }
        public decimal InstallmentPrincipalBilled { get; set; }
        public decimal InstallmentInterestAndFees { get; set; }
        public decimal AdjustedDebtMovement { get; set; }
        // Unbilled installment principal at the month's cutoffs.
        public decimal InstallmentBalance { get; set; }
    }
}
