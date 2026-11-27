using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.ScheduledPayment.Dtos;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.ScheduledPayment.Queries.GetAll
{
    public class GetAllScheduledPaymentQueryHandler(ILogger<GetAllScheduledPaymentQueryHandler> logger, IMapper mapper, IScheduledPaymentRepository repository) : IRequestHandler<GetAllScheduledPaymentQuery, IEnumerable<ScheduledPaymentDto>>
    {
        public async Task<IEnumerable<ScheduledPaymentDto>> Handle(GetAllScheduledPaymentQuery request, CancellationToken cancellationToken)
        {
            var data = await repository.GetAllWithTransactionsAsync(request.IsActive);
            data = data.Where(x => request.TransactionType == null || x.TransactionType == request.TransactionType);

            return mapper.Map<IEnumerable<ScheduledPaymentDto>>(data).ToList();
        }
    }
}
