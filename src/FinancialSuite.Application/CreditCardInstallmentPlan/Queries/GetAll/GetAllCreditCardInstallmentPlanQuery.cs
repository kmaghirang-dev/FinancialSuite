using MediatR;
using FinancialSuite.Application.CreditCardInstallmentPlan.Dtos;

namespace FinancialSuite.Application.CreditCardInstallmentPlan.Queries.GetAll
{
    public class GetAllCreditCardInstallmentPlanQuery : IRequest<IEnumerable<CreditCardInstallmentPlanDto>>
    {
        // Null lists the plans of every card.
        public Guid? CreditCardId { get; set; }
    }
}
