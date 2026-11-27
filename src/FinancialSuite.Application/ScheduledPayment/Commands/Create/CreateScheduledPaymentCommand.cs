using MediatR;

namespace FinancialSuite.Application.ScheduledPayment.Commands.Create
{
    public class CreateScheduledPaymentCommand : IRequest<Guid>, IScheduledPaymentFields
    {
        public string TransactionType { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public Guid CategoryId { get; set; }
        public Guid? CategoryDetailId { get; set; }
        public Guid PaymentMethodId { get; set; }
        public string FrequencyUnit { get; set; } = string.Empty;
        public int FrequencyInterval { get; set; } = 1;
        public DateOnly NextTransactionDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public string? Remarks { get; set; }
        // Recurring ON/OFF; ON adds the transaction straight away when the next transaction date is today or earlier.
        public bool IsEnabled { get; set; } = true;
    }
}
