using MediatR;

namespace FinancialSuite.Application.Loan.Commands.Create
{
    public class CreateLoanCommand : IRequest<Guid>, ILoanFields
    {
        public string Name { get; set; } = string.Empty;
        public Guid LoanTypeId { get; set; }
        public decimal? TotalAmount { get; set; }
        public decimal? MonthlyAmortization { get; set; }
        public int? TermValue { get; set; }
        public string TermUnit { get; set; } = string.Empty;
        public DateOnly StartDate { get; set; }
        public int PaymentDueDay { get; set; }
        public string? PaymentMethod { get; set; }
        public string? Notes { get; set; }
    }
}
