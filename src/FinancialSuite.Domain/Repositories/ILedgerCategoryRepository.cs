using FinancialSuite.Domain.Entities;

namespace FinancialSuite.Domain.Repositories
{
    // The ledger category tree (TransactionType roots + TransactionCategory nodes).
    public interface ILedgerCategoryRepository
    {
        // Every root and node, tracked, with parents and children linked.
        Task<List<DropDownDetail>> GetTreeAsync();
        Task<DropDownCategory?> GetListAsync(string value);
        // Rows of every user that use each node (transactions, recurring payments, saved transactions, legacy columns).
        Task<Dictionary<Guid, int>> GetUsageCountsAsync();
        Task<bool> IsInUseAsync(Guid dropDownDetailId);
        void Add(DropDownDetail node);
        void Remove(DropDownDetail node);
        Task SaveChanges();
    }
}
