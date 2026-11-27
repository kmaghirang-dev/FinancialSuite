using MediatR;

namespace FinancialSuite.Application.LoanAdvanceAdjustment.Commands.Delete
{
    public class DeleteLoanAdvanceAdjustmentCommand(Guid id) : IRequest
    {
        public Guid Id { get; } = id;
    }
}
