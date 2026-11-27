using MediatR;
using FinancialSuite.Application.LoanPayment.Commands.SyncLedger;
using FinancialSuite.Application.ScheduledPayment.Commands.GenerateDue;

namespace FinancialSuite.API.BackgroundServices
{
    // Once a day (and at startup) adds the ledger rows for recurring payments and installments that have come due,
    // catching up on any billing dates missed while the API was down. Runs outside a request, so it is a system
    // operation over every user's schedules; duplicates are impossible (one row per schedule and billing date).
    public class ScheduledPaymentBackgroundService(IServiceScopeFactory scopeFactory, ILogger<ScheduledPaymentBackgroundService> logger) : BackgroundService
    {
        private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(1);

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            DateOnly? lastRun = null;
            using var timer = new PeriodicTimer(CheckInterval);

            do
            {
                var today = DateOnly.FromDateTime(DateTime.Today);
                if (lastRun == today) continue;

                try
                {
                    using var scope = scopeFactory.CreateScope();
                    var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                    await mediator.Send(new GenerateDueScheduledPaymentsCommand(), stoppingToken);
                    // Every loan payment has its Money Out row (adds any missing, e.g. payments recorded before this existed).
                    await mediator.Send(new SyncLoanPaymentLedgerCommand(), stoppingToken);
                    lastRun = today;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Retried on the next check.
                    logger.LogError(ex, "Generating due scheduled payments failed");
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
