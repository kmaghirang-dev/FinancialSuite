using System.ComponentModel.DataAnnotations;

namespace FinancialSuite.Domain.Entities
{
    // A recurring money in or money out. It is never money itself: it generates LedgerTransaction rows on each billing
    // date. Billing dates are always counted from StartDate (StartDate + k x interval) so they never drift; editing the
    // next transaction date re-anchors StartDate to it.
    public class ScheduledPayment
    {
        [Key]
        public Guid ScheduledPaymentId { get; set; }
        // "Income" or "Expense" (LedgerTransactionTypes).
        [MaxLength(10)]
        public string TransactionType { get; set; } = string.Empty;
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public Guid CategoryId { get; set; }
        public Guid? CategoryDetailId { get; set; }
        public Guid PaymentMethodId { get; set; }
        // Day / Week / Month / Year (FrequencyUnits) x FrequencyInterval.
        [MaxLength(10)]
        public string FrequencyUnit { get; set; } = string.Empty;
        public int FrequencyInterval { get; set; }
        public DateOnly StartDate { get; set; }
        // Next billing date to generate; null once the end date has passed.
        public DateOnly? NextGenerationDate { get; set; }
        public DateOnly? EndDate { get; set; }
        // Recurring ON/OFF. Turning it off keeps generated rows; turning it on resumes from the next billing date.
        public bool IsEnabled { get; set; }
        [MaxLength(1000)]
        public string Remarks { get; set; } = string.Empty;
        [MaxLength(100)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime DateCreated { get; set; }
        [MaxLength(100)]
        public string UpdatedBy { get; set; } = string.Empty;
        public DateTime DateUpdated { get; set; }
        // False = archived: kept with its history, no longer generates or shows in the overview.
        public bool IsActive { get; set; }
        public DropDownCategory? Category { get; set; }
        public DropDownDetail? CategoryDetail { get; set; }
        public DropDownDetail? PaymentMethod { get; set; }
        public List<LedgerTransaction> Transactions { get; set; } = new List<LedgerTransaction>();
    }
}
