namespace FinancialSuite.Application.LoanAdvanceDeduction.Dtos
{
    public class LoanAdvanceDeductionDto
    {
        public Guid LoanAdvanceDeductionId { get; set; }
        public Guid LoanId { get; set; }
        public int PeriodNumber { get; set; }
        public decimal Amount { get; set; }
        public DateOnly DeductionDate { get; set; }
        public bool IsReversed { get; set; }
        public DateTime? ReversedDate { get; set; }
        public string ReversalReason { get; set; } = string.Empty;
        public string CreatedBy { get; set; } = string.Empty;
        public string DateCreated { get; set; } = string.Empty;
        public string UpdatedBy { get; set; } = string.Empty;
    }
}
