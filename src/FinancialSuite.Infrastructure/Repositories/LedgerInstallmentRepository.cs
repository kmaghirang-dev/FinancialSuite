using Microsoft.EntityFrameworkCore;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Domain.Repositories;
using FinancialSuite.Infrastructure.Persistence;

namespace FinancialSuite.Infrastructure.Repositories
{
    internal class LedgerInstallmentRepository(MyApplicationDbContext dbContext)
        : BaseRepository<LedgerInstallment>(dbContext), ILedgerInstallmentRepository
    {
        public override async Task<LedgerInstallment?> GetByIdAsync(Guid id)
        {
            await DbContext.LoadLedgerCategoryTreeAsync();
            return await WithLookups().FirstOrDefaultAsync(x => x.LedgerInstallmentId == id);
        }

        public async Task<IEnumerable<LedgerInstallment>> GetAllAsync(string? transactionType)
        {
            await DbContext.LoadLedgerCategoryTreeAsync();
            return await WithLookups()
                .Where(x => transactionType == null || x.TransactionType == transactionType)
                .OrderByDescending(x => x.FirstDueDate)
                .ThenBy(x => x.Name)
                .ToListAsync();
        }

        public void Add(LedgerInstallment installment) => DbContext.LedgerInstallments.Add(installment);

        public void RemoveMonth(LedgerTransaction month) => DbContext.LedgerTransactions.Remove(month);

        private IQueryable<LedgerInstallment> WithLookups()
            => DbContext.LedgerInstallments
                .Include(x => x.TransactionCategory)
                .Include(x => x.PaymentMethod)
                .Include(x => x.Transactions);
    }
}
