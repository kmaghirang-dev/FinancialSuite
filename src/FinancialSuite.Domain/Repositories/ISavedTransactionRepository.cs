using FinancialSuite.Domain.Entities;

namespace FinancialSuite.Domain.Repositories
{
    public interface ISavedTransactionRepository : IBaseRepository<SavedTransaction>
    {
        // With category (and its tree) and payment method loaded; ordered by name.
        Task<IEnumerable<SavedTransaction>> GetAllAsync(string? transactionType, bool? isActive);
        Task<bool> NameExistsAsync(string transactionType, string name, Guid? exceptId);
    }
}
