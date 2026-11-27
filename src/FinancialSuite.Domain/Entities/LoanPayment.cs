using System.ComponentModel.DataAnnotations;

namespace FinancialSuite.Domain.Entities
{
    // Cash actually paid toward a loan month. Amount is kept as entered; AppliedAmount is the part that covered the month
    // and AdvanceAmount the excess, which becomes advance for later months. Both are recalculated whenever the loan changes.
    public class LoanPayment
    {
        [Key]
        public Guid LoanPaymentId { get; set; }
        public Guid LoanId { get; set; }
        // 1-based month of the loan term this payment is for.
        public int PeriodNumber { get; set; }
        public DateOnly PaymentDate { get; set; }
        public decimal Amount { get; set; }
        public decimal AppliedAmount { get; set; }
        public decimal AdvanceAmount { get; set; }
        [MaxLength(100)]
        public string ReferenceNumber { get; set; } = string.Empty;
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
