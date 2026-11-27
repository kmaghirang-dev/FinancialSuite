using System.ComponentModel.DataAnnotations;

namespace FinancialSuite.Domain.Entities
{
    // Advance used to cover (part of) a loan month. Never deleted: a reversal keeps the row as audit history and
    // returns the amount to the advance balance.
    public class LoanAdvanceDeduction
    {
        [Key]
        public Guid LoanAdvanceDeductionId { get; set; }
        public Guid LoanId { get; set; }
        public int PeriodNumber { get; set; }
        public decimal Amount { get; set; }
        // The covered month's due date, or later when the advance only became available then.
        public DateOnly DeductionDate { get; set; }
        public bool IsReversed { get; set; }
        public DateTime? ReversedDate { get; set; }
        [MaxLength(500)]
        public string ReversalReason { get; set; } = string.Empty;
        [MaxLength(100)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime DateCreated { get; set; }
        [MaxLength(100)]
        public string UpdatedBy { get; set; } = string.Empty;
        public DateTime DateUpdated { get; set; }
        public Loan? Loan { get; set; }
    }
}
