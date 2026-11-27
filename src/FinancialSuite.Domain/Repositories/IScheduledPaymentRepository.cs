using FinancialSuite.Domain.Entities;

namespace FinancialSuite.Domain.Repositories
{
    public interface IScheduledPaymentRepository : IBaseRepository<ScheduledPayment>
    {
        // With category, payment method and generated/linked ledger rows loaded.
        Task<ScheduledPayment?> GetWithTransactionsAsync(Guid id);
        Task<IEnumerable<ScheduledPayment>> GetAllWithTransactionsAsync(bool? isActive);
        // Active, enabled schedules with a billing date on or before the given date; read by the daily generation job.
        Task<IEnumerable<Guid>> GetDueIdsAsync(DateOnly date);
        // Runs the work in a transaction that first locks the schedule row, so two runs cannot generate the same period.
        Task<T> InScheduleTransactionAsync<T>(Guid scheduledPaymentId, Func<Task<T>> work);
        void AddTransaction(LedgerTransaction transaction);
    }
}
