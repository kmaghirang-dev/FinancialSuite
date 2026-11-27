using MediatR;

namespace FinancialSuite.Application.Loan.Commands.Update
{
    public class UpdateLoanCommand : IRequest, ILoanFields
    {
        public Guid LoanId { get; set; }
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
        // Only Inactive is kept as sent; Active and FullyPaid are set from the remaining balance.
        public string Status { get; set; } = string.Empty;
    }
}
