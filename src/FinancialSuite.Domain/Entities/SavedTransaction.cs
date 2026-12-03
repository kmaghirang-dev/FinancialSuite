using System.ComponentModel.DataAnnotations;

namespace FinancialSuite.Domain.Entities
{
    // A reusable Money In / Money Out template (e.g. House Rent). Choosing it fills the transaction form; it never
    // creates a transaction itself and is never linked to the rows made from it.
    public class SavedTransaction
    {
        [Key]
        public Guid SavedTransactionId { get; set; }
        // "Income" or "Expense" (LedgerTransactionTypes).
        [MaxLength(10)]
        public string TransactionType { get; set; } = string.Empty;
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;
        // Copied into the transaction's description; the name is used when empty.
        [MaxLength(200)]
        public string Description { get; set; } = string.Empty;
        // Default amount; null for amounts that change every time.
        public decimal? Amount { get; set; }
        public Guid TransactionCategoryId { get; set; }
        public Guid? PaymentMethodId { get; set; }
        [MaxLength(1000)]
        public string Remarks { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        [MaxLength(100)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime DateCreated { get; set; }
        [MaxLength(100)]
        public string UpdatedBy { get; set; } = string.Empty;
        public DateTime DateUpdated { get; set; }
        public DropDownDetail? TransactionCategory { get; set; }
        public DropDownDetail? PaymentMethod { get; set; }
    }
}
