using MediatR;

namespace FinancialSuite.Application.LoanAdvanceDeduction.Commands.Reverse
{
    // Returns the amount to the advance balance and keeps the row as history. The month it covered is then left to
    // cash (or a manual "apply advance"); the automatic run does not deduct it again.
    public class ReverseLoanAdvanceDeductionCommand : IRequest
    {
        public Guid LoanAdvanceDeductionId { get; set; }
        public string? Reason { get; set; }
    }
}
