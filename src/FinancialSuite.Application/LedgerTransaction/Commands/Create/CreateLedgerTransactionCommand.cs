using MediatR;

namespace FinancialSuite.Application.LedgerTransaction.Commands.Create
{
    public class CreateLedgerTransactionCommand : IRequest<Guid>, ILedgerTransactionFields
    {
        public string TransactionType { get; set; } = string.Empty;
        public DateOnly TransactionDate { get; set; }
        public string Description { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public Guid CategoryId { get; set; }
        public Guid? CategoryDetailId { get; set; }
        public Guid PaymentMethodId { get; set; }
        public Guid? ScheduledPaymentId { get; set; }
        public string? ExternalReference { get; set; }
        public string? Remarks { get; set; }
    }
}
