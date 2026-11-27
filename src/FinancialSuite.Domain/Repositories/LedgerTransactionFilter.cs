namespace FinancialSuite.Domain.Repositories
{
    // Every filter is optional; From/To are inclusive transaction dates.
    public class LedgerTransactionFilter
    {
        public DateOnly? From { get; set; }
        public DateOnly? To { get; set; }
        public string? TransactionType { get; set; }
        // A DropDownCategory (Expense.* / Income.*).
        public Guid? CategoryId { get; set; }
        public Guid? CategoryDetailId { get; set; }
        public Guid? PaymentMethodId { get; set; }
        public Guid? ScheduledPaymentId { get; set; }
        public string? SearchPhrase { get; set; }
    }
}
