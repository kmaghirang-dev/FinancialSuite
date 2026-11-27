using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.ScheduledPayment.Dtos;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.ScheduledPayment.Queries.GetById
{
    public class GetByIdScheduledPaymentQueryHandler(ILogger<GetByIdScheduledPaymentQueryHandler> logger, IMapper mapper, IScheduledPaymentRepository repository) : IRequestHandler<GetByIdScheduledPaymentQuery, ScheduledPaymentDto>
    {
        public async Task<ScheduledPaymentDto> Handle(GetByIdScheduledPaymentQuery request, CancellationToken cancellationToken)
        {
            var id = request.Id;
            var data = await repository.GetWithTransactionsAsync(id) ??
                       throw new NotFoundException(nameof(Domain.Entities.ScheduledPayment), id.ToString());

            return mapper.Map<ScheduledPaymentDto>(data);
        }
    }
}
