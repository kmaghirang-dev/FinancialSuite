using System.ComponentModel.DataAnnotations;

namespace FinancialSuite.Domain.Entities
{
    // One statement of account (SOA). Its closing balance covers activity up to PeriodEndDate (the cutoff).
    public class CreditCardStatement
    {
        [Key]
        public Guid CreditCardStatementId { get; set; }
        public Guid CreditCardId { get; set; }
        public DateOnly StatementDate { get; set; }
        public DateOnly PeriodStartDate { get; set; }
        public DateOnly PeriodEndDate { get; set; }
        // Always the previous statement's closing balance (or the card's initial balance); kept in sync on every change.
        public decimal OpeningBalance { get; set; }
        public decimal ClosingBalance { get; set; }
        // Optional breakdown copied from the SOA. Null = not entered; the period's figures are then derived from the
        // balances, payments and installment plans. Installment conversions and monthly installment charges are never
        // entered here: they come from the card's installment plans.
        // New purchases, excluding installment charges.
        public decimal? Purchases { get; set; }
        // Finance charges on the revolving balance, excluding installment interest.
        public decimal? InterestCharges { get; set; }
        // Late, annual and other fees, excluding installment processing fees.
        public decimal? Fees { get; set; }
        public decimal? RefundsAndCredits { get; set; }
        // Any other change to the balance; positive increases the debt.
        public decimal? OtherAdjustments { get; set; }
        [MaxLength(1000)]
        public string Notes { get; set; } = string.Empty;
        [MaxLength(100)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime DateCreated { get; set; }
        [MaxLength(100)]
        public string UpdatedBy { get; set; } = string.Empty;
        public DateTime DateUpdated { get; set; }
        public CreditCard? CreditCard { get; set; }
    }
}
