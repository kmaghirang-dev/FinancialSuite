using MediatR;

namespace FinancialSuite.Application.LoanAdvanceAdjustment.Commands.Create
{
    public class CreateLoanAdvanceAdjustmentCommand : IRequest<Guid>, ILoanAdvanceAdjustmentFields
    {
        public Guid LoanId { get; set; }
        public string Type { get; set; } = string.Empty;
        public DateOnly AdjustmentDate { get; set; }
        public decimal Amount { get; set; }
        public string? Notes { get; set; }
    }
}
