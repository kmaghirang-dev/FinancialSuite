namespace FinancialSuite.Application.CreditCardStatement.Dtos
{
    public class CreditCardStatementDto
    {
        public Guid CreditCardStatementId { get; set; }
        public Guid CreditCardId { get; set; }
        public string CreditCardName { get; set; } = string.Empty;
        public DateOnly StatementDate { get; set; }
        public DateOnly PeriodStartDate { get; set; }
        public DateOnly PeriodEndDate { get; set; }
        public decimal OpeningBalance { get; set; }
        public decimal ClosingBalance { get; set; }
        // Optional SOA breakdown; blank = not entered. Installment conversions and charges come from the installment plans.
        public decimal? Purchases { get; set; }
        public decimal? InterestCharges { get; set; }
        public decimal? Fees { get; set; }
        public decimal? RefundsAndCredits { get; set; }
        public decimal? OtherAdjustments { get; set; }
        public string Notes { get; set; } = string.Empty;
        public string CreatedBy { get; set; } = string.Empty;
        public string DateCreated { get; set; } = string.Empty;
        public string UpdatedBy { get; set; } = string.Empty;
        public string DateUpdated { get; set; } = string.Empty;
    }

    // What saving a statement would produce, shown before it is saved.
    public class CreditCardStatementPreviewDto
    {
        // Derived: the day after the previous cutoff.
        public DateOnly PeriodStartDate { get; set; }
        public DateOnly? DueDate { get; set; }
        public decimal PreviousBalance { get; set; }
        public DateOnly PreviousCutoffDate { get; set; }
        // True when the previous balance is the card's initial balance rather than a statement.
        public bool OpensFromInitialBalance { get; set; }
        public DateOnly? PreviousStatementDate { get; set; }
        public decimal PaymentsSincePrevious { get; set; }
        public int PaymentCount { get; set; }
        // Null until a closing balance is given.
        public decimal? NewBalance { get; set; }
        public decimal? EstimatedNetActivity { get; set; }
        // Bank SOA difference.
        public decimal? NetDebtMovement { get; set; }
        // Known without a closing balance: they come from the card's installment plans.
        public decimal InstallmentConversions { get; set; }
        public int InstallmentConversionCount { get; set; }
        public decimal InstallmentPrincipalBilled { get; set; }
        public decimal InstallmentInterestBilled { get; set; }
        public decimal InstallmentFeesBilled { get; set; }
        // Change in total debt; DebtStatus comes from this.
        public decimal? AdjustedDebtMovement { get; set; }
        public string? DebtStatus { get; set; }
        // Null unless both a closing balance and a breakdown are given.
        public decimal? ReconciliationDifference { get; set; }
        // Statements after this one whose opening balance and activity will be recalculated.
        public int LaterStatementCount { get; set; }
        // Why the statement cannot be saved as entered (e.g. an overlapping period); null when it can.
        public string? Problem { get; set; }
    }
}
