using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.CreditCardInstallmentPlan.Dtos;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.CreditCardInstallmentPlan.Queries.GetById
{
    public class GetByIdCreditCardInstallmentPlanQueryHandler(ILogger<GetByIdCreditCardInstallmentPlanQueryHandler> logger, IMapper mapper, ICreditCardInstallmentPlanRepository repository) : IRequestHandler<GetByIdCreditCardInstallmentPlanQuery, CreditCardInstallmentPlanDto>
    {
        public async Task<CreditCardInstallmentPlanDto> Handle(GetByIdCreditCardInstallmentPlanQuery request, CancellationToken cancellationToken)
        {
            var id = request.Id;
            var data = await repository.GetByIdAsync(id) ??
                       throw new NotFoundException(nameof(Domain.Entities.CreditCardInstallmentPlan), id.ToString());

            return mapper.Map<CreditCardInstallmentPlanDto>(data).WithPosition(data, DateOnly.FromDateTime(DateTime.Today));
        }
    }
}
