using FinancialSuite.Application.LedgerTransaction.Calculations;

namespace FinancialSuite.Application.LedgerTransaction.Dtos
{
    public class LedgerTransactionDto : ILedgerCategoryFields
    {
        public Guid LedgerTransactionId { get; set; }
        public string TransactionType { get; set; } = string.Empty;
        public DateOnly TransactionDate { get; set; }
        public string Description { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        // The chosen category node; the fields below describe it (see ILedgerCategoryFields).
        public Guid TransactionCategoryId { get; set; }
        public Guid CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public Guid? CategoryDetailId { get; set; }
        public string CategoryDetailName { get; set; } = string.Empty;
        public string CategoryPath { get; set; } = string.Empty;
        public Guid PaymentMethodId { get; set; }
        public string PaymentMethodName { get; set; } = string.Empty;
        // Manual, Recurring, Loan or Installment.
        public string Source { get; set; } = string.Empty;
        public Guid? ScheduledPaymentId { get; set; }
        public string ScheduledPaymentName { get; set; } = string.Empty;
        public DateOnly? ScheduledPeriodDate { get; set; }
        // Set when the row mirrors a loan payment (changed only through the Loan Tracker).
        public Guid? LoanPaymentId { get; set; }
        public Guid? LoanId { get; set; }
        public string LoanName { get; set; } = string.Empty;
        // Set on the months of an installment (changed only through the installment): "Titan 22 · 2 of 6".
        public Guid? LedgerInstallmentId { get; set; }
        public int? InstallmentNumber { get; set; }
        public int? InstallmentTermMonths { get; set; }
        public string ExternalReference { get; set; } = string.Empty;
        public string Remarks { get; set; } = string.Empty;
        public string CreatedBy { get; set; } = string.Empty;
        public string DateCreated { get; set; } = string.Empty;
        public string UpdatedBy { get; set; } = string.Empty;
        public string DateUpdated { get; set; } = string.Empty;
    }
}
