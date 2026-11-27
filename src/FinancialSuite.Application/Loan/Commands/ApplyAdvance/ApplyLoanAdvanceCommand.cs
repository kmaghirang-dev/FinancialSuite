using MediatR;

namespace FinancialSuite.Application.Loan.Commands.ApplyAdvance
{
    // Uses the loan's advance balance on its due months that are still short, oldest first. Auto-deduct types do this
    // on their own; this is how a manual-payment loan (or a month whose deduction was reversed) uses its advance.
    // Returns the number of advance deductions created.
    public class ApplyLoanAdvanceCommand(Guid loanId) : IRequest<int>
    {
        public Guid LoanId { get; } = loanId;
    }
}
