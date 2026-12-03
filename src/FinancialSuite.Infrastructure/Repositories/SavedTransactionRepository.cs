using Microsoft.EntityFrameworkCore;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Domain.Repositories;
using FinancialSuite.Infrastructure.Persistence;

namespace FinancialSuite.Infrastructure.Repositories
{
    internal class SavedTransactionRepository(MyApplicationDbContext dbContext)
        : BaseRepository<SavedTransaction>(dbContext), ISavedTransactionRepository
    {
        public override async Task<SavedTransaction?> GetByIdAsync(Guid id)
        {
            await DbContext.LoadLedgerCategoryTreeAsync();
            return await WithLookups().FirstOrDefaultAsync(x => x.SavedTransactionId == id);
        }

        public async Task<IEnumerable<SavedTransaction>> GetAllAsync(string? transactionType, bool? isActive)
        {
            await DbContext.LoadLedgerCategoryTreeAsync();
            return await WithLookups()
                .Where(x => (transactionType == null || x.TransactionType == transactionType) &&
                            (isActive == null || x.IsActive == isActive))
                .OrderBy(x => x.Name)
                .ToListAsync();
        }

        // Per user: the ownership filter limits this to the current user's saved transactions.
        public async Task<bool> NameExistsAsync(string transactionType, string name, Guid? exceptId)
            => await DbContext.SavedTransactions
                .AnyAsync(x => x.TransactionType == transactionType && x.Name == name && x.SavedTransactionId != exceptId);

        private IQueryable<SavedTransaction> WithLookups()
            => DbContext.SavedTransactions
                .Include(x => x.TransactionCategory)
                .Include(x => x.PaymentMethod);
    }
}
