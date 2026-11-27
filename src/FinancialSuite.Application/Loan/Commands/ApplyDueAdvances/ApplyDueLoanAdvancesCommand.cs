using MediatR;

namespace FinancialSuite.Application.Loan.Commands.ApplyDueAdvances
{
    // Sent once a day by the background job (a system operation, so it covers every user's loans): each auto-deduct
    // loan's advance covers the months that have come due. Returns the number of advance deductions created.
    public class ApplyDueLoanAdvancesCommand : IRequest<int>
    {
    }
}
