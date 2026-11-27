using FinancialSuite.Domain.Entities;

namespace FinancialSuite.Domain.Repositories
{
    public interface ICreditCardInstallmentPlanRepository : IBaseRepository<CreditCardInstallmentPlan>
    {
        // Plans of one card, or of every card when creditCardId is null; newest conversion first.
        Task<IEnumerable<CreditCardInstallmentPlan>> GetAllByCardAsync(Guid? creditCardId);
    }
}
