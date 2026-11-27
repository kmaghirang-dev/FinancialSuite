using MediatR;

namespace FinancialSuite.Application.CreditCardStatement.Commands.Create
{
    // The opening balance is not sent: it is always the previous statement's closing balance.
    public class CreateCreditCardStatementCommand : IRequest<Guid>, ICreditCardStatementFields
    {
        public Guid CreditCardId { get; set; }
        public DateOnly StatementDate { get; set; }
        public DateOnly PeriodStartDate { get; set; }
        public DateOnly PeriodEndDate { get; set; }
        public decimal ClosingBalance { get; set; }
        // Optional SOA breakdown; blank = not entered. Installment conversions and charges come from the installment plans.
        public decimal? Purchases { get; set; }
        public decimal? InterestCharges { get; set; }
        public decimal? Fees { get; set; }
        public decimal? RefundsAndCredits { get; set; }
        public decimal? OtherAdjustments { get; set; }
        public string? Notes { get; set; }
    }
}
