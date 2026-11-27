namespace FinancialSuite.Application.LoanAdvanceAdjustment.Dtos
{
    public class LoanAdvanceAdjustmentDto
    {
        public Guid LoanAdvanceAdjustmentId { get; set; }
        public Guid LoanId { get; set; }
        public DateOnly AdjustmentDate { get; set; }
        // Withdrawal or Deposit.
        public string Type { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Notes { get; set; } = string.Empty;
        public string CreatedBy { get; set; } = string.Empty;
        public string DateCreated { get; set; } = string.Empty;
        public string UpdatedBy { get; set; } = string.Empty;
        public string DateUpdated { get; set; } = string.Empty;
    }
}
