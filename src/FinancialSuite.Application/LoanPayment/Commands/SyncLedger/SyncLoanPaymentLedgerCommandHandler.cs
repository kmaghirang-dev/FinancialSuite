using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LoanPayment.Commands.SyncLedger
{
    public class SyncLoanPaymentLedgerCommandHandler(
        ILogger<SyncLoanPaymentLedgerCommandHandler> logger,
        ILedgerTransactionRepository repository) : IRequestHandler<SyncLoanPaymentLedgerCommand, int>
    {
        public const string SystemActor = "LoanLedgerSync";

        public async Task<int> Handle(SyncLoanPaymentLedgerCommand request, CancellationToken cancellationToken)
        {
            var lookups = await LoanPaymentLedger.GetLookupsAsync(repository);
            if (lookups == null)
            {
                logger.LogWarning("Loan payment ledger sync skipped: the ledger dropdowns are not seeded");
                return 0;
            }

            var rows = (await repository.GetLoanPaymentRowsAsync()).ToDictionary(x => x.LoanPaymentId!.Value);
            var changed = 0;

            foreach (var payment in await repository.GetLoanPaymentsAsync())
            {
                if (payment.Loan == null) continue;

                if (!LoanPaymentLedger.IsMirrored(payment))
                {
                    // Before the ledger start: no Money Out row.
                    if (rows.TryGetValue(payment.LoanPaymentId, out var earlyRow))
                    {
                        repository.Remove(earlyRow);
                        changed++;
                    }
                    continue;
                }

                if (!rows.TryGetValue(payment.LoanPaymentId, out var row))
                {
                    repository.Add(LoanPaymentLedger.NewRow(payment, payment.Loan, lookups, SystemActor));
                    changed++;
                }
                else if (LoanPaymentLedger.Apply(row, payment, payment.Loan, lookups))
                {
                    row.UpdatedBy = SystemActor;
                    changed++;
                }
            }

            if (changed > 0) await repository.SaveChanges();

            logger.LogInformation("Loan payment ledger sync added, updated or removed {Count} Money Out row(s)", changed);
            return changed;
        }
    }
}
