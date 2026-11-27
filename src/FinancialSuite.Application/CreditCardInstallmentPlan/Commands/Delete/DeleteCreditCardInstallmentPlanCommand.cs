using MediatR;

namespace FinancialSuite.Application.CreditCardInstallmentPlan.Commands.Delete
{
    public class DeleteCreditCardInstallmentPlanCommand(Guid id) : IRequest
    {
        public Guid Id { get; } = id;
    }
}
