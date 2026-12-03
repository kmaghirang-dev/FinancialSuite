namespace FinancialSuite.Application.SavedTransaction.Dtos
{
    // A saved transaction with a due day that has no row yet in the month asked for.
    public class PendingSavedTransactionDto
    {
        public SavedTransactionDto SavedTransaction { get; set; } = new();
        // The due day in that month (the last day when the month is shorter).
        public DateOnly DueDate { get; set; }
        // Due before today.
        public bool IsOverdue { get; set; }
    }
}
