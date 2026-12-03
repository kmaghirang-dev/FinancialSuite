using FinancialSuite.Domain.Entities;

namespace FinancialSuite.Domain.Repositories
{
    public interface ILedgerInstallmentRepository : IBaseRepository<LedgerInstallment>
    {
        // GetByIdAsync loads the category (and its tree), payment method and every month, tracked so they can be changed.
        // GetAllAsync: same lookups, ordered by first due date, newest first.
        Task<IEnumerable<LedgerInstallment>> GetAllAsync(string? transactionType);
        // Tracked but not saved; the caller saves with the rest of its unit of work.
        void Add(LedgerInstallment installment);
        void RemoveMonth(LedgerTransaction month);
    }
}
