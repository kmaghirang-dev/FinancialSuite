using MediatR;

namespace FinancialSuite.Application.LoanAdvanceAdjustment.Commands.Update
{
    public class UpdateLoanAdvanceAdjustmentCommand : IRequest, ILoanAdvanceAdjustmentFields
    {
        public Guid LoanAdvanceAdjustmentId { get; set; }
        public string Type { get; set; } = string.Empty;
        public DateOnly AdjustmentDate { get; set; }
        public decimal Amount { get; set; }
        public string? Notes { get; set; }
    }
}
