using MediatR;
using FinancialSuite.Application.Loan.Commands.ApplyDueAdvances;

namespace FinancialSuite.API.BackgroundServices
{
    // Once a day (and at startup) lets each auto-deduct loan's advance cover the months that have come due, the way
    // the bank's auto-debit would. Runs outside a request, so it is a system operation over every user's loans.
    public class LoanAdvanceBackgroundService(IServiceScopeFactory scopeFactory, ILogger<LoanAdvanceBackgroundService> logger) : BackgroundService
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
                    await mediator.Send(new ApplyDueLoanAdvancesCommand(), stoppingToken);
                    lastRun = today;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Retried on the next check.
                    logger.LogError(ex, "Applying due loan advances failed");
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
