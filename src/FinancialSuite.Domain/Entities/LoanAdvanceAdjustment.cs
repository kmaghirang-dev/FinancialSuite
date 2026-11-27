using System.ComponentModel.DataAnnotations;

namespace FinancialSuite.Domain.Entities
{
    // Money taken out of (Withdrawal) or put into (Deposit) a loan's advance outside the monthly payments,
    // e.g. borrowing from the auto-debit balance, paying it back, bank interest or charges.
    public class LoanAdvanceAdjustment
    {
        [Key]
        public Guid LoanAdvanceAdjustmentId { get; set; }
        public Guid LoanId { get; set; }
        public DateOnly AdjustmentDate { get; set; }
        // LoanAdjustmentTypes: Withdrawal or Deposit.
        [MaxLength(20)]
        public string Type { get; set; } = string.Empty;
        // Always positive; Type gives the direction.
        public decimal Amount { get; set; }
        [MaxLength(1000)]
        public string Notes { get; set; } = string.Empty;
        [MaxLength(100)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime DateCreated { get; set; }
        [MaxLength(100)]
        public string UpdatedBy { get; set; } = string.Empty;
        public DateTime DateUpdated { get; set; }
        public Loan? Loan { get; set; }
    }
}
