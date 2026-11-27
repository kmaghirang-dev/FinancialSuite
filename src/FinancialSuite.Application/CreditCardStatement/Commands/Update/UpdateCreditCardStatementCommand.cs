using MediatR;

namespace FinancialSuite.Application.CreditCardStatement.Commands.Update
{
    public class UpdateCreditCardStatementCommand : IRequest, ICreditCardStatementFields
    {
        public Guid CreditCardStatementId { get; set; }
        // A statement stays on its card; this must match the stored card.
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
