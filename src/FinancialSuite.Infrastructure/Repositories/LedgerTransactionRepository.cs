using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using FinancialSuite.Application.Common;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Domain.Repositories;
using FinancialSuite.Infrastructure.Persistence;

namespace FinancialSuite.Infrastructure.Repositories
{
    internal class LedgerTransactionRepository(MyApplicationDbContext dbContext)
        : BaseRepository<LedgerTransaction>(dbContext), ILedgerTransactionRepository
    {
        public override async Task<LedgerTransaction?> GetByIdAsync(Guid id)
            => await WithLookups().FirstOrDefaultAsync(x => x.LedgerTransactionId == id);

        public async Task<(IEnumerable<LedgerTransaction>, int)> GetAllMatchingAsync(LedgerTransactionFilter filter, int pageSize, int pageNumber, string? sortBy, SortDirection? sortDirection)
        {
            var searchPhraseLower = filter.SearchPhrase?.ToLower();

            var baseQuery = WithLookups()
                .Where(x =>
                    (filter.From == null || x.TransactionDate >= filter.From) &&
                    (filter.To == null || x.TransactionDate <= filter.To) &&
                    (filter.TransactionType == null || x.TransactionType == filter.TransactionType) &&
                    (filter.CategoryId == null || x.CategoryId == filter.CategoryId) &&
                    (filter.CategoryDetailId == null || x.CategoryDetailId == filter.CategoryDetailId) &&
                    (filter.PaymentMethodId == null || x.PaymentMethodId == filter.PaymentMethodId) &&
                    (filter.ScheduledPaymentId == null || x.ScheduledPaymentId == filter.ScheduledPaymentId) &&
                    (searchPhraseLower == null ||
                     x.Description.ToLower().Contains(searchPhraseLower) ||
                     x.Remarks.ToLower().Contains(searchPhraseLower) ||
                     x.ExternalReference.ToLower().Contains(searchPhraseLower))
                )
                .OrderByDescending(x => x.TransactionDate)
                .ThenByDescending(x => x.DateCreated);

            var totalCount = await baseQuery.CountAsync();

            if (sortBy != null)
            {
                var columnSelector = new Dictionary<string, Expression<Func<LedgerTransaction, object>>>
                {
                    { nameof(LedgerTransaction.TransactionDate), r => r.TransactionDate },
                    { nameof(LedgerTransaction.Amount), r => r.Amount },
                    { nameof(LedgerTransaction.Description), r => r.Description },
                    { nameof(LedgerTransaction.DateCreated), r => r.DateCreated }
                };

                var selectedColumn = columnSelector[sortBy];

                baseQuery = (sortDirection == SortDirection.Ascending
                    ? baseQuery.OrderBy(selectedColumn)
                    : baseQuery.OrderByDescending(selectedColumn))
                    .ThenByDescending(x => x.DateCreated);
            }

            var data = await baseQuery
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (data, totalCount);
        }

        public async Task<IEnumerable<LedgerTransaction>> GetForPeriodAsync(DateOnly from, DateOnly to)
            => await WithLookups()
                .Where(x => x.TransactionDate >= from && x.TransactionDate <= to)
                .ToListAsync();

        public async Task<DropDownDetail?> GetDropDownDetailAsync(Guid dropDownDetailId)
            => await DbContext.DropDownDetails
                .Include(x => x.DropDownCategory)
                .FirstOrDefaultAsync(x => x.DropDownDetailId == dropDownDetailId);

        public async Task<DropDownCategory?> GetDropDownCategoryAsync(Guid dropDownCategoryId)
            => await DbContext.DropDownCategories
                .Include(x => x.DropDownDetails)
                .FirstOrDefaultAsync(x => x.DropDownCategoryId == dropDownCategoryId);

        public async Task<DropDownCategory?> GetDropDownCategoryByValueAsync(string value)
            => await DbContext.DropDownCategories
                .Include(x => x.DropDownDetails)
                .FirstOrDefaultAsync(x => x.Value == value);

        public async Task<LedgerTransaction?> GetByLoanPaymentIdAsync(Guid loanPaymentId)
            => await DbContext.LedgerTransactions.FirstOrDefaultAsync(x => x.LoanPaymentId == loanPaymentId);

        public async Task<IEnumerable<LedgerTransaction>> GetLoanPaymentRowsAsync()
            => await DbContext.LedgerTransactions.Where(x => x.LoanPaymentId != null).ToListAsync();

        public async Task<IEnumerable<LoanPayment>> GetLoanPaymentsAsync()
            => await DbContext.LoanPayments.Include(x => x.Loan).ToListAsync();

        public void Add(LedgerTransaction transaction) => DbContext.LedgerTransactions.Add(transaction);

        public void Remove(LedgerTransaction transaction) => DbContext.LedgerTransactions.Remove(transaction);

        public async Task<IEnumerable<DropDownCategory>> GetLedgerDropDownCategoriesAsync()
            => await DbContext.DropDownCategories
                .Include(x => x.DropDownDetails!.Where(d => d.IsActive).OrderBy(d => d.DisplayValue))
                .Where(x => x.IsActive &&
                            (x.Value == DropDownCategoryValues.PaymentMethod ||
                             x.Value.StartsWith(DropDownCategoryValues.ExpenseCategoryPrefix) ||
                             x.Value.StartsWith(DropDownCategoryValues.IncomeCategoryPrefix)))
                .OrderBy(x => x.Value)
                .ToListAsync();

        public async Task<bool> ExternalReferenceExistsAsync(string externalReference, Guid? exceptId)
            => await DbContext.LedgerTransactions
                .AnyAsync(x => x.ExternalReference == externalReference && x.LedgerTransactionId != exceptId);

        private IQueryable<LedgerTransaction> WithLookups()
            => DbContext.LedgerTransactions
                .Include(x => x.Category)
                .Include(x => x.CategoryDetail)
                .Include(x => x.PaymentMethod)
                .Include(x => x.ScheduledPayment)
                .Include(x => x.LoanPayment).ThenInclude(x => x!.Loan);
    }
}
