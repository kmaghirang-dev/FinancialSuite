using FinancialSuite.Application.Common;
using FinancialSuite.Domain.Entities;

namespace FinancialSuite.Domain.Repositories
{
    public interface ILedgerTransactionRepository : IBaseRepository<LedgerTransaction>
    {
        Task<(IEnumerable<LedgerTransaction>, int)> GetAllMatchingAsync(LedgerTransactionFilter filter, int pageSize, int pageNumber, string? sortBy, SortDirection? sortDirection);
        // Rows dated from..to (inclusive) with category, subcategory, payment method and schedule loaded; read by the reports.
        Task<IEnumerable<LedgerTransaction>> GetForPeriodAsync(DateOnly from, DateOnly to);
        Task<DropDownDetail?> GetDropDownDetailAsync(Guid dropDownDetailId);
        // With its details (the subcategories) loaded.
        Task<DropDownCategory?> GetDropDownCategoryAsync(Guid dropDownCategoryId);
        Task<DropDownCategory?> GetDropDownCategoryByValueAsync(string value);
        // Active PaymentMethod and Expense.* / Income.* categories with their active details.
        Task<IEnumerable<DropDownCategory>> GetLedgerDropDownCategoriesAsync();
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
