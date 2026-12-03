using FinancialSuite.Application.Common;
using FinancialSuite.Domain.Entities;

namespace FinancialSuite.Domain.Repositories
{
    public interface ILedgerTransactionRepository : IBaseRepository<LedgerTransaction>
    {
        Task<(IEnumerable<LedgerTransaction>, int)> GetAllMatchingAsync(LedgerTransactionFilter filter, int pageSize, int pageNumber, string? sortBy, SortDirection? sortDirection);
        // Rows dated from..to (inclusive) with category (and its tree), payment method and schedule loaded; read by the reports.
        Task<IEnumerable<LedgerTransaction>> GetForPeriodAsync(DateOnly from, DateOnly to);
        Task<DropDownDetail?> GetDropDownDetailAsync(Guid dropDownDetailId);
        Task<DropDownCategory?> GetDropDownCategoryByValueAsync(string value);
        // Every Money In / Money Out root and category node (active or not), with parents and children linked.
        Task<List<DropDownDetail>> GetCategoryTreeAsync();
        // One category node with the whole tree loaded (its parent chain and children are set).
        Task<DropDownDetail?> GetCategoryNodeAsync(Guid dropDownDetailId);
        Task<bool> ExternalReferenceExistsAsync(string externalReference, Guid? exceptId);
        // Loan payments: their mirrored Money Out row, and payments that have none yet (with their loan loaded).
        Task<LedgerTransaction?> GetByLoanPaymentIdAsync(Guid loanPaymentId);
        Task<IEnumerable<LedgerTransaction>> GetLoanPaymentRowsAsync();
        Task<IEnumerable<LoanPayment>> GetLoanPaymentsAsync();
        // Tracked but not saved; the caller saves with the rest of its unit of work.
        void Add(LedgerTransaction transaction);
        void Remove(LedgerTransaction transaction);
    }
}
