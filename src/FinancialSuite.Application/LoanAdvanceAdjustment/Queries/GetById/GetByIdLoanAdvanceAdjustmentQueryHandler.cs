using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.LoanAdvanceAdjustment.Dtos;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LoanAdvanceAdjustment.Queries.GetById
{
    public class GetByIdLoanAdvanceAdjustmentQueryHandler(ILogger<GetByIdLoanAdvanceAdjustmentQueryHandler> logger, IMapper mapper, ILoanRepository repository) : IRequestHandler<GetByIdLoanAdvanceAdjustmentQuery, LoanAdvanceAdjustmentDto>
    {
        public async Task<LoanAdvanceAdjustmentDto> Handle(GetByIdLoanAdvanceAdjustmentQuery request, CancellationToken cancellationToken)
        {
            var id = request.Id;
            var data = await repository.GetAdvanceAdjustmentAsync(id) ??
                       throw new NotFoundException(nameof(Domain.Entities.LoanAdvanceAdjustment), id.ToString());

            return mapper.Map<LoanAdvanceAdjustmentDto>(data);
        }
    }
}
