using System.ComponentModel.DataAnnotations;

namespace FinancialSuite.Domain.Entities
{
    // An amount paid (or received) over a number of months, e.g. ₱8,595 shoes over 6 months. It is never money
    // itself: it owns one LedgerTransaction per month (InstallmentNumber 1..TermMonths), created up front and kept in
    // step with it. Its id is the reference every month shares. The total is never stored: it is the sum of the months.
    public class LedgerInstallment
    {
        [Key]
        public Guid LedgerInstallmentId { get; set; }
        // "Income" or "Expense" (LedgerTransactionTypes).
        [MaxLength(10)]
        public string TransactionType { get; set; } = string.Empty;
        // Copied into every month's description.
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;
        // A TransactionCategory value with no active children; copied onto every month.
        public Guid TransactionCategoryId { get; set; }
        public Guid PaymentMethodId { get; set; }
        // Month k is due on FirstDueDate + (k - 1) months.
        public DateOnly FirstDueDate { get; set; }
        public int TermMonths { get; set; }
        // The usual monthly amount; months added when the term is extended get this amount. Individual months may differ.
        public decimal MonthlyAmount { get; set; }
        [MaxLength(1000)]
        public string Remarks { get; set; } = string.Empty;
        [MaxLength(100)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime DateCreated { get; set; }
        [MaxLength(100)]
        public string UpdatedBy { get; set; } = string.Empty;
        public DateTime DateUpdated { get; set; }
        public DropDownDetail? TransactionCategory { get; set; }
        public DropDownDetail? PaymentMethod { get; set; }
        public List<LedgerTransaction> Transactions { get; set; } = new List<LedgerTransaction>();
    }
}
