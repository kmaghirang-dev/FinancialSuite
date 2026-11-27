using MediatR;
using FinancialSuite.Application.ScheduledPayment.Dtos;

namespace FinancialSuite.Application.ScheduledPayment.Queries.GetOverview
{
    public class GetScheduledPaymentOverviewQuery : IRequest<ScheduledPaymentOverviewDto>
    {
        // How far ahead the upcoming list looks.
        public int Days { get; set; } = 30;
    }
}
