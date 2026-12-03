using Microsoft.EntityFrameworkCore;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Infrastructure.Persistence;

namespace FinancialSuite.Infrastructure.Repositories
{
    internal static class LedgerCategoryTreeLoader
    {
        // Loads (tracked) every Money In / Money Out root and category node. EF links the tracked nodes to each other, so
        // any category loaded in the same context gets its whole parent chain and its children, at any depth. The tree
        // is small (tens of rows), so it is cheaper than recursive queries.
        public static async Task<List<DropDownDetail>> LoadLedgerCategoryTreeAsync(this MyApplicationDbContext dbContext)
            => await dbContext.DropDownDetails
                .Include(x => x.DropDownCategory)
                .Where(x => x.DropDownCategory!.Value == DropDownCategoryValues.TransactionType ||
                            x.DropDownCategory!.Value == DropDownCategoryValues.TransactionCategory)
                .ToListAsync();
    }
}
