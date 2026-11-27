using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Loan.Calculations;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.Loan.Commands.ApplyDueAdvances
{
    public class ApplyDueLoanAdvancesCommandHandler(
        ILogger<ApplyDueLoanAdvancesCommandHandler> logger,
        ILoanRepository repository) : IRequestHandler<ApplyDueLoanAdvancesCommand, int>
    {
        public async Task<int> Handle(ApplyDueLoanAdvancesCommand request, CancellationToken cancellationToken)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var total = 0;

            foreach (var id in await repository.GetAutoDeductLoanIdsAsync())
            {
                total += await repository.InLoanTransactionAsync(id, async () =>
                {
                    var data = await repository.GetWithHistoryAsync(id);
                    if (data == null) return 0;

                    var created = LoanAllocator.Recalculate(data, today, LoanAllocator.SystemActor);
                    created.ForEach(repository.AddAdvanceDeduction);

                    await repository.SaveChanges();
                    return created.Count;
                });
            }

            logger.LogInformation("Loan advance job created {Count} advance deduction(s)", total);
            return total;
        }
    }
}
