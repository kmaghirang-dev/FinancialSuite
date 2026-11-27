using MediatR;

namespace FinancialSuite.Application.ScheduledPayment.Commands.Update
{
    // Changes apply to transactions not yet generated; rows already in the ledger keep their values.
    public class UpdateScheduledPaymentCommand : IRequest, IScheduledPaymentFields
    {
        public Guid ScheduledPaymentId { get; set; }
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
    }
}
