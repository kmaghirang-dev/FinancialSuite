using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.CreditCardInstallmentPlan.Dtos;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.CreditCardInstallmentPlan.Queries.GetAll
{
    public class GetAllCreditCardInstallmentPlanQueryHandler(ILogger<GetAllCreditCardInstallmentPlanQueryHandler> logger, IMapper mapper, ICreditCardInstallmentPlanRepository repository) : IRequestHandler<GetAllCreditCardInstallmentPlanQuery, IEnumerable<CreditCardInstallmentPlanDto>>
    {
        public async Task<IEnumerable<CreditCardInstallmentPlanDto>> Handle(GetAllCreditCardInstallmentPlanQuery request, CancellationToken cancellationToken)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var data = await repository.GetAllByCardAsync(request.CreditCardId);
            return data.Select(plan => mapper.Map<CreditCardInstallmentPlanDto>(plan).WithPosition(plan, today)).ToList();
        }
    }
}
