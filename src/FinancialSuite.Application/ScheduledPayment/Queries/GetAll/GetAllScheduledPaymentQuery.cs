using MediatR;
using FinancialSuite.Application.ScheduledPayment.Dtos;

namespace FinancialSuite.Application.ScheduledPayment.Queries.GetAll
{
    public class GetAllScheduledPaymentQuery : IRequest<IEnumerable<ScheduledPaymentDto>>
    {
        // Null returns archived schedules too.
        public bool? IsActive { get; set; } = true;
        // Income or Expense; null returns both.
        public string? TransactionType { get; set; }
    }
}
