using FinancialSuite.Application.LedgerTransaction.Calculations;

namespace FinancialSuite.Application.ScheduledPayment.Dtos
{
    public class ScheduledPaymentDto : ILedgerCategoryFields
    {
        public Guid ScheduledPaymentId { get; set; }
        public string TransactionType { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public Guid TransactionCategoryId { get; set; }
        public Guid CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public Guid? CategoryDetailId { get; set; }
        public string CategoryDetailName { get; set; } = string.Empty;
        public string CategoryPath { get; set; } = string.Empty;
        public Guid PaymentMethodId { get; set; }
        public string PaymentMethodName { get; set; } = string.Empty;
        public string FrequencyUnit { get; set; } = string.Empty;
        public int FrequencyInterval { get; set; }
        public DateOnly StartDate { get; set; }
        // The next transaction that will be added; null once the end date has passed.
        public DateOnly? NextGenerationDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public bool IsEnabled { get; set; }
        public string Remarks { get; set; } = string.Empty;
        public bool IsActive { get; set; }

        // Derived. Active / Disabled / Ended (end date passed) / Archived.
        public string Status { get; set; } = string.Empty;
        public decimal MonthlyEquivalent { get; set; }
        public decimal TotalToDate { get; set; }
        public int TransactionCount { get; set; }

        public string CreatedBy { get; set; } = string.Empty;
        public string DateCreated { get; set; } = string.Empty;
        public string UpdatedBy { get; set; } = string.Empty;
        public string DateUpdated { get; set; } = string.Empty;
    }
}
