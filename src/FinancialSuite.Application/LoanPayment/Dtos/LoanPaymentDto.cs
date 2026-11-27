namespace FinancialSuite.Application.LoanPayment.Dtos
{
    public class LoanPaymentDto
    {
        public Guid LoanPaymentId { get; set; }
        public Guid LoanId { get; set; }
        public int PeriodNumber { get; set; }
        public DateOnly PaymentDate { get; set; }
        // As entered; AppliedAmount + AdvanceAmount.
        public decimal Amount { get; set; }
        public decimal AppliedAmount { get; set; }
        public decimal AdvanceAmount { get; set; }
        public string ReferenceNumber { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
        public string CreatedBy { get; set; } = string.Empty;
        public string DateCreated { get; set; } = string.Empty;
        public string UpdatedBy { get; set; } = string.Empty;
        public string DateUpdated { get; set; } = string.Empty;
    }
}
