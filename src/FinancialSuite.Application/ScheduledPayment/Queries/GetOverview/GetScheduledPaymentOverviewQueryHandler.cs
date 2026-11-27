using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.ScheduledPayment.Calculations;
using FinancialSuite.Application.ScheduledPayment.Dtos;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.ScheduledPayment.Queries.GetOverview
{
    public class GetScheduledPaymentOverviewQueryHandler(ILogger<GetScheduledPaymentOverviewQueryHandler> logger, IMapper mapper, IScheduledPaymentRepository repository) : IRequestHandler<GetScheduledPaymentOverviewQuery, ScheduledPaymentOverviewDto>
    {
        public async Task<ScheduledPaymentOverviewDto> Handle(GetScheduledPaymentOverviewQuery request, CancellationToken cancellationToken)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var schedules = (await repository.GetAllWithTransactionsAsync(true)).ToList();
            var generating = schedules.Where(x => x.IsEnabled && x.NextGenerationDate != null).ToList();

            var upcoming = schedules
                .SelectMany(schedule => ScheduledPaymentSchedule.Upcoming(schedule, today, today.AddDays(request.Days))
                    .Select(date => new UpcomingScheduledPaymentDto
                    {
                        ScheduledPaymentId = schedule.ScheduledPaymentId,
                        TransactionType = schedule.TransactionType,
                        Name = schedule.Name,
                        Date = date,
                        Amount = schedule.Amount,
                        PaymentMethodName = schedule.PaymentMethod?.DisplayValue ?? string.Empty
                    }))
                .OrderBy(x => x.Date)
                .ThenBy(x => x.Name)
                .ToList();

            return new ScheduledPaymentOverviewDto
            {
                UpcomingDays = request.Days,
                ActiveCount = generating.Count,
                DisabledCount = schedules.Count(x => !x.IsEnabled),
                MonthlyMoneyIn = generating.Where(x => x.TransactionType == LedgerTransactionTypes.Income).Sum(ScheduledPaymentSchedule.MonthlyEquivalent),
                MonthlyMoneyOut = generating.Where(x => x.TransactionType == LedgerTransactionTypes.Expense).Sum(ScheduledPaymentSchedule.MonthlyEquivalent),
                Upcoming = upcoming,
                Items = mapper.Map<List<ScheduledPaymentDto>>(schedules)
            };
        }
    }
}
