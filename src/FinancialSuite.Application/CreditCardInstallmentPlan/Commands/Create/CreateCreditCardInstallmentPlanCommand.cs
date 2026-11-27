using MediatR;

namespace FinancialSuite.Application.CreditCardInstallmentPlan.Commands.Create
{
    public class CreateCreditCardInstallmentPlanCommand : IRequest<Guid>, ICreditCardInstallmentPlanFields
    {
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
