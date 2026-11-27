using Microsoft.EntityFrameworkCore;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Domain.Repositories;
using FinancialSuite.Infrastructure.Persistence;

namespace FinancialSuite.Infrastructure.Repositories
{
    internal class LoanRepository(MyApplicationDbContext dbContext)
        : BaseRepository<Loan>(dbContext), ILoanRepository
    {
        public async Task<Loan?> GetWithHistoryAsync(Guid id)
            => await WithHistory().FirstOrDefaultAsync(x => x.LoanId == id);

        public async Task<IEnumerable<Loan>> GetAllWithHistoryAsync(bool? isActive)
            => await WithHistory()
                .Where(x => isActive == null || x.IsActive == isActive)
                .OrderBy(x => x.Name)
                .ThenBy(x => x.LoanId)
                .ToListAsync();

        public async Task<DropDownDetail?> GetLoanTypeAsync(Guid loanTypeId)
            => await DbContext.DropDownDetails
                .Include(x => x.DropDownCategory)
                .FirstOrDefaultAsync(x => x.DropDownDetailId == loanTypeId);

        public async Task<T> InLoanTransactionAsync<T>(Guid loanId, Func<Task<T>> work)
        {
            await using var transaction = await DbContext.Database.BeginTransactionAsync();

            // A no-op update takes the row lock, which is held until commit; a second request for the same loan waits here.
            await DbContext.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE Loans SET DateUpdated = DateUpdated WHERE LoanId = {loanId}");

            var result = await work();
            await transaction.CommitAsync();
            return result;
        }

        public async Task InLoanTransactionAsync(Guid loanId, Func<Task> work)
            => await InLoanTransactionAsync(loanId, async () =>
            {
                await work();
                return true;
            });

        public async Task<LoanPayment?> GetPaymentAsync(Guid loanPaymentId)
            => await DbContext.LoanPayments.FirstOrDefaultAsync(x => x.LoanPaymentId == loanPaymentId);

        public async Task<LoanAdvanceDeduction?> GetAdvanceDeductionAsync(Guid loanAdvanceDeductionId)
            => await DbContext.LoanAdvanceDeductions.FirstOrDefaultAsync(x => x.LoanAdvanceDeductionId == loanAdvanceDeductionId);

        public async Task<LoanAdvanceAdjustment?> GetAdvanceAdjustmentAsync(Guid loanAdvanceAdjustmentId)
            => await DbContext.LoanAdvanceAdjustments.FirstOrDefaultAsync(x => x.LoanAdvanceAdjustmentId == loanAdvanceAdjustmentId);

        public async Task<IEnumerable<Guid>> GetAutoDeductLoanIdsAsync()
            => await DbContext.Loans
                .Where(x => x.IsActive && x.Status == LoanStatuses.Active && x.LoanType != null && x.LoanType.SupportsAutoDeduction)
                .Select(x => x.LoanId)
                .ToListAsync();

        public void AddPayment(LoanPayment payment) => DbContext.LoanPayments.Add(payment);

        public void RemovePayment(LoanPayment payment) => DbContext.LoanPayments.Remove(payment);

        public void AddAdvanceDeduction(LoanAdvanceDeduction deduction) => DbContext.LoanAdvanceDeductions.Add(deduction);

        public void AddAdvanceAdjustment(LoanAdvanceAdjustment adjustment) => DbContext.LoanAdvanceAdjustments.Add(adjustment);

        public void RemoveAdvanceAdjustment(LoanAdvanceAdjustment adjustment) => DbContext.LoanAdvanceAdjustments.Remove(adjustment);

        private IQueryable<Loan> WithHistory()
            => DbContext.Loans
                .Include(x => x.LoanType)
                .Include(x => x.Payments)
                .Include(x => x.AdvanceDeductions)
                .Include(x => x.AdvanceAdjustments)
                .AsSplitQuery();
    }
}
