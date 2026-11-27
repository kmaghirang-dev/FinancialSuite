using MediatR;

namespace FinancialSuite.Application.LoanPayment.Commands.Update
{
    // A payment stays on its loan; only its month, date, amount and text change.
    public class UpdateLoanPaymentCommand : IRequest, ILoanPaymentFields
    {
        public Guid LoanPaymentId { get; set; }
        public int? PeriodNumber { get; set; }
        public DateOnly PaymentDate { get; set; }
        public decimal Amount { get; set; }
        public string? ReferenceNumber { get; set; }
        public string? Notes { get; set; }
    }
}
