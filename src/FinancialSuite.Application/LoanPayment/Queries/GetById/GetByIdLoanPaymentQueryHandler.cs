using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.LoanPayment.Dtos;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LoanPayment.Queries.GetById
{
    public class GetByIdLoanPaymentQueryHandler(ILogger<GetByIdLoanPaymentQueryHandler> logger, IMapper mapper, ILoanRepository repository) : IRequestHandler<GetByIdLoanPaymentQuery, LoanPaymentDto>
    {
        public async Task<LoanPaymentDto> Handle(GetByIdLoanPaymentQuery request, CancellationToken cancellationToken)
        {
            var id = request.Id;
            var data = await repository.GetPaymentAsync(id) ??
                       throw new NotFoundException(nameof(Domain.Entities.LoanPayment), id.ToString());

            return mapper.Map<LoanPaymentDto>(data);
        }
    }
}
