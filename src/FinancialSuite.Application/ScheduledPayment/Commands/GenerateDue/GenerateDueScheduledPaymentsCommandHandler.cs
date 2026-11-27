using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.ScheduledPayment.Calculations;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.ScheduledPayment.Commands.GenerateDue
{
    public class GenerateDueScheduledPaymentsCommandHandler(
        ILogger<GenerateDueScheduledPaymentsCommandHandler> logger,
        IScheduledPaymentRepository repository) : IRequestHandler<GenerateDueScheduledPaymentsCommand, int>
    {
        public async Task<int> Handle(GenerateDueScheduledPaymentsCommand request, CancellationToken cancellationToken)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var total = 0;

            foreach (var id in await repository.GetDueIdsAsync(today))
            {
                total += await repository.InScheduleTransactionAsync(id, async () =>
                {
                    var data = await repository.GetWithTransactionsAsync(id);
                    if (data == null) return 0;

                    var created = ScheduledPaymentSchedule.Generate(data, today, ScheduledPaymentSchedule.SystemActor);
                    created.ForEach(repository.AddTransaction);

                    await repository.SaveChanges();
                    return created.Count;
                });
            }

            logger.LogInformation("Scheduled payment job created {Count} ledger transaction(s)", total);
            return total;
        }
    }
}
