using MediatR;

namespace FinancialSuite.Application.CreditCardInstallmentPlan.Commands.Update
{
    public class UpdateCreditCardInstallmentPlanCommand : IRequest, ICreditCardInstallmentPlanFields
    {
        public Guid CreditCardInstallmentPlanId { get; set; }
        // May differ from the stored card, to fix a plan recorded on the wrong card.
        public Guid CreditCardId { get; set; }
        public DateOnly ConversionDate { get; set; }
        public decimal ConvertedAmount { get; set; }
        public int TermMonths { get; set; }
        public decimal MonthlyAmortization { get; set; }
        public decimal ProcessingFee { get; set; }
        public DateOnly FirstBillingDate { get; set; }
        public DateOnly? PreTerminationDate { get; set; }
        public string? Reference { get; set; }
        public string? Notes { get; set; }
    }
}
