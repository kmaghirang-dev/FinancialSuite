using FinancialSuite.Application.CreditCard.Calculations;

namespace FinancialSuite.Application.CreditCardInstallmentPlan.Dtos
{
    public class CreditCardInstallmentPlanDto
    {
        public Guid CreditCardInstallmentPlanId { get; set; }
        public Guid CreditCardId { get; set; }
        public string CreditCardName { get; set; } = string.Empty;
        public DateOnly ConversionDate { get; set; }
        public decimal ConvertedAmount { get; set; }
        public int TermMonths { get; set; }
        public decimal MonthlyAmortization { get; set; }
        public decimal ProcessingFee { get; set; }
        public DateOnly FirstBillingDate { get; set; }
        public DateOnly? PreTerminationDate { get; set; }
        public string Reference { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;

        // Calculated from the schedule as of today.
        public string Status { get; set; } = string.Empty;
        // Converted on or before the card's initial balance date: part of the starting debt.
        public bool IsPreExisting { get; set; }
        public int BilledCount { get; set; }
        public int RemainingCount { get; set; }
        public decimal PrincipalBilled { get; set; }
        public decimal UnbilledPrincipal { get; set; }
        public decimal RemainingInterest { get; set; }
        public decimal RemainingObligation { get; set; }
        public decimal TotalInterest { get; set; }
        public DateOnly? NextBillingDate { get; set; }
        public DateOnly? LastBillingDate { get; set; }
        public List<InstallmentCharge> Schedule { get; set; } = [];

        public string CreatedBy { get; set; } = string.Empty;
        public string DateCreated { get; set; } = string.Empty;
        public string UpdatedBy { get; set; } = string.Empty;
        public string DateUpdated { get; set; } = string.Empty;

        public CreditCardInstallmentPlanDto WithPosition(Domain.Entities.CreditCardInstallmentPlan plan, DateOnly today)
        {
            var ledgerPlan = CreditCardInstallmentCalculator.ToLedger(plan);
            var position = CreditCardInstallmentCalculator.Position(ledgerPlan, today, plan.CreditCard?.InitialBalanceDate ?? DateOnly.MinValue);
            Status = position.Status;
            IsPreExisting = position.IsPreExisting;
            BilledCount = position.BilledCount;
            RemainingCount = position.RemainingCount;
            PrincipalBilled = position.PrincipalBilled;
            UnbilledPrincipal = position.UnbilledPrincipal;
            RemainingInterest = position.RemainingInterest;
            RemainingObligation = position.RemainingObligation;
            TotalInterest = position.TotalInterest;
            NextBillingDate = position.NextBillingDate;
            LastBillingDate = position.LastBillingDate;
            Schedule = CreditCardInstallmentCalculator.Schedule(ledgerPlan);
            return this;
        }
    }
}
