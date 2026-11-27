using MediatR;
using FinancialSuite.Application.CreditCardInstallmentPlan.Dtos;

namespace FinancialSuite.Application.CreditCardInstallmentPlan.Queries.GetById
{
    public class GetByIdCreditCardInstallmentPlanQuery(Guid id) : IRequest<CreditCardInstallmentPlanDto>
    {
        public Guid Id { get; } = id;
    }
}
