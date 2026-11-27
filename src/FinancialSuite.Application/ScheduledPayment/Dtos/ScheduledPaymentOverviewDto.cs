namespace FinancialSuite.Application.ScheduledPayment.Dtos
{
    // Projections only. These are never added to the actual totals in the ledger report.
    public class ScheduledPaymentOverviewDto
    {
        public int UpcomingDays { get; set; }
        public int ActiveCount { get; set; }
        public int DisabledCount { get; set; }
        // Monthly equivalents of the active, enabled recurring payments (yearly = x 12).
        public decimal MonthlyMoneyIn { get; set; }
        public decimal MonthlyMoneyOut { get; set; }
        // Transactions that will be added within UpcomingDays.
        public List<UpcomingScheduledPaymentDto> Upcoming { get; set; } = new List<UpcomingScheduledPaymentDto>();
        public List<ScheduledPaymentDto> Items { get; set; } = new List<ScheduledPaymentDto>();
    }

    public class UpcomingScheduledPaymentDto
    {
        public Guid ScheduledPaymentId { get; set; }
        public string TransactionType { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public DateOnly Date { get; set; }
        public decimal Amount { get; set; }
        public string PaymentMethodName { get; set; } = string.Empty;
    }
}
