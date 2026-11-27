using MediatR;

namespace FinancialSuite.Application.LoanPayment.Commands.Delete
{
    public class DeleteLoanPaymentCommand(Guid id) : IRequest
    {
        public Guid Id { get; } = id;
    }
}
