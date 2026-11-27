using FinancialSuite.Domain.Entities;

namespace FinancialSuite.Domain.Repositories
{
    public interface ILoanRepository : IBaseRepository<Loan>
    {
        // Loans with their type, payments and advance deductions loaded, which LoanLedgerCalculator and LoanAllocator need.
        Task<Loan?> GetWithHistoryAsync(Guid id);
        Task<IEnumerable<Loan>> GetAllWithHistoryAsync(bool? isActive);
        Task<DropDownDetail?> GetLoanTypeAsync(Guid loanTypeId);
        // Runs the work in a transaction that first locks the loan row, so two requests cannot allocate the same advance.
        Task<T> InLoanTransactionAsync<T>(Guid loanId, Func<Task<T>> work);
        Task InLoanTransactionAsync(Guid loanId, Func<Task> work);
        Task<LoanPayment?> GetPaymentAsync(Guid loanPaymentId);
        Task<LoanAdvanceDeduction?> GetAdvanceDeductionAsync(Guid loanAdvanceDeductionId);
        Task<LoanAdvanceAdjustment?> GetAdvanceAdjustmentAsync(Guid loanAdvanceAdjustmentId);
        // Active, non-archived loans whose type applies advance automatically; read by the daily advance job.
        Task<IEnumerable<Guid>> GetAutoDeductLoanIdsAsync();
        void AddPayment(LoanPayment payment);
        void RemovePayment(LoanPayment payment);
        void AddAdvanceDeduction(LoanAdvanceDeduction deduction);
        void AddAdvanceAdjustment(LoanAdvanceAdjustment adjustment);
        void RemoveAdvanceAdjustment(LoanAdvanceAdjustment adjustment);
    }
}
