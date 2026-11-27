using MediatR;
using FinancialSuite.Application.ScheduledPayment.Dtos;

namespace FinancialSuite.Application.ScheduledPayment.Queries.GetById
{
    public class GetByIdScheduledPaymentQuery(Guid id) : IRequest<ScheduledPaymentDto>
    {
        public Guid Id { get; } = id;
    }
}
