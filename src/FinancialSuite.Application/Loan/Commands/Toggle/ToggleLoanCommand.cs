using MediatR;

namespace FinancialSuite.Application.Loan.Commands.Toggle
{
    // IsActive = false is the soft delete (the DELETE endpoint sends it): history is kept but the loan leaves the dashboard.
    public class ToggleLoanCommand : IRequest
    {
        public Guid LoanId { get; set; }
        public bool IsActive { get; set; }
    }
}
