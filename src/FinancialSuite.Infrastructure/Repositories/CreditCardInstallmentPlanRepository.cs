using Microsoft.EntityFrameworkCore;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Domain.Repositories;
using FinancialSuite.Infrastructure.Persistence;

namespace FinancialSuite.Infrastructure.Repositories
{
    internal class CreditCardInstallmentPlanRepository(MyApplicationDbContext dbContext)
        : BaseRepository<CreditCardInstallmentPlan>(dbContext), ICreditCardInstallmentPlanRepository
    {
        public override async Task<CreditCardInstallmentPlan?> GetByIdAsync(Guid id)
            => await DbContext.CreditCardInstallmentPlans
                .Include(x => x.CreditCard)
                .FirstOrDefaultAsync(x => x.CreditCardInstallmentPlanId == id);

        public async Task<IEnumerable<CreditCardInstallmentPlan>> GetAllByCardAsync(Guid? creditCardId)
            => await DbContext.CreditCardInstallmentPlans
                .Include(x => x.CreditCard)
                .Where(x => creditCardId == null || x.CreditCardId == creditCardId)
                .OrderByDescending(x => x.ConversionDate)
                .ThenByDescending(x => x.DateCreated)
                .ToListAsync();
    }
}
