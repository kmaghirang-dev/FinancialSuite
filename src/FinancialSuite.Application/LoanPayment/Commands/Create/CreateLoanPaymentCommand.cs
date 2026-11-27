using MediatR;

namespace FinancialSuite.Application.LoanPayment.Commands.Create
{
    public class CreateLoanPaymentCommand : IRequest<Guid>, ILoanPaymentFields
    {
        public Guid LoanId { get; set; }
        public int? PeriodNumber { get; set; }
        public DateOnly PaymentDate { get; set; }
        public decimal Amount { get; set; }
        public string? ReferenceNumber { get; set; }
        public string? Notes { get; set; }
    }
}
