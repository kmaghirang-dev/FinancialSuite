using Microsoft.EntityFrameworkCore;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Domain.Repositories;
using FinancialSuite.Infrastructure.Persistence;

namespace FinancialSuite.Infrastructure.Repositories
{
    internal class LedgerCategoryRepository(MyApplicationDbContext dbContext) : ILedgerCategoryRepository
    {
        public async Task<List<DropDownDetail>> GetTreeAsync() => await dbContext.LoadLedgerCategoryTreeAsync();

        public async Task<DropDownCategory?> GetListAsync(string value)
            => await dbContext.DropDownCategories.FirstOrDefaultAsync(x => x.Value == value);

        // Usage is counted across every user (query filters off): a seeded category used by anyone must not be deleted.
        public async Task<Dictionary<Guid, int>> GetUsageCountsAsync()
        {
            var ids = await dbContext.LedgerTransactions.IgnoreQueryFilters().Select(x => x.TransactionCategoryId)
                .Concat(dbContext.ScheduledPayments.IgnoreQueryFilters().Select(x => x.TransactionCategoryId))
                .Concat(dbContext.SavedTransactions.IgnoreQueryFilters().Select(x => x.TransactionCategoryId))
                .Concat(dbContext.LedgerInstallments.IgnoreQueryFilters().Select(x => x.TransactionCategoryId))
                .ToListAsync();

            return ids.GroupBy(x => x).ToDictionary(x => x.Key, x => x.Count());
        }

        public async Task<bool> IsInUseAsync(Guid id)
            => await dbContext.LedgerTransactions.IgnoreQueryFilters().AnyAsync(x => x.TransactionCategoryId == id || x.LegacyCategoryDetailId == id || x.LegacyCategoryId == id) ||
               await dbContext.ScheduledPayments.IgnoreQueryFilters().AnyAsync(x => x.TransactionCategoryId == id || x.LegacyCategoryDetailId == id || x.LegacyCategoryId == id) ||
               await dbContext.SavedTransactions.IgnoreQueryFilters().AnyAsync(x => x.TransactionCategoryId == id) ||
               await dbContext.LedgerInstallments.IgnoreQueryFilters().AnyAsync(x => x.TransactionCategoryId == id);

        public void Add(DropDownDetail node) => dbContext.DropDownDetails.Add(node);

        public void Remove(DropDownDetail node) => dbContext.DropDownDetails.Remove(node);

        public async Task SaveChanges() => await dbContext.SaveChangesAsync();
    }
}
