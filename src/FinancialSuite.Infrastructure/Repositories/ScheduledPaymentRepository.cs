using Microsoft.EntityFrameworkCore;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Domain.Repositories;
using FinancialSuite.Infrastructure.Persistence;

namespace FinancialSuite.Infrastructure.Repositories
{
    internal class ScheduledPaymentRepository(MyApplicationDbContext dbContext)
        : BaseRepository<ScheduledPayment>(dbContext), IScheduledPaymentRepository
    {
        public async Task<ScheduledPayment?> GetWithTransactionsAsync(Guid id)
        {
            await DbContext.LoadLedgerCategoryTreeAsync();
            return await WithTransactions().FirstOrDefaultAsync(x => x.ScheduledPaymentId == id);
        }

        public async Task<IEnumerable<ScheduledPayment>> GetAllWithTransactionsAsync(bool? isActive)
        {
            await DbContext.LoadLedgerCategoryTreeAsync();
            return await WithTransactions()
                .Where(x => isActive == null || x.IsActive == isActive)
                .OrderBy(x => x.Name)
                .ThenBy(x => x.ScheduledPaymentId)
                .ToListAsync();
        }

        public async Task<IEnumerable<Guid>> GetDueIdsAsync(DateOnly date)
            => await DbContext.ScheduledPayments
                .Where(x => x.IsActive && x.IsEnabled && x.NextGenerationDate != null && x.NextGenerationDate <= date)
                .Select(x => x.ScheduledPaymentId)
                .ToListAsync();

        public async Task<T> InScheduleTransactionAsync<T>(Guid scheduledPaymentId, Func<Task<T>> work)
        {
            await using var transaction = await DbContext.Database.BeginTransactionAsync();

            // A no-op update takes the row lock, which is held until commit; a second run for the same schedule waits here.
            await DbContext.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE ScheduledPayments SET DateUpdated = DateUpdated WHERE ScheduledPaymentId = {scheduledPaymentId}");

            var result = await work();
            await transaction.CommitAsync();
            return result;
        }

        public void AddTransaction(LedgerTransaction transaction) => DbContext.LedgerTransactions.Add(transaction);

        private IQueryable<ScheduledPayment> WithTransactions()
            => DbContext.ScheduledPayments
                .Include(x => x.TransactionCategory)
                .Include(x => x.PaymentMethod)
                .Include(x => x.Transactions)
                .AsSplitQuery();
    }
}
