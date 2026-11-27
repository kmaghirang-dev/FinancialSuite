namespace FinancialSuite.Application.CreditCard.Calculations
{
    public static class InstallmentPlanStatus
    {
        public const string Active = "Active";
        public const string Completed = "Completed";
        public const string PreTerminated = "Pre-terminated";
    }

    public record LedgerInstallmentPlan(
        Guid PlanId,
        DateOnly ConversionDate,
        decimal ConvertedAmount,
        int TermMonths,
        decimal MonthlyAmortization,
        decimal ProcessingFee,
        DateOnly FirstBillingDate,
        DateOnly? PreTerminationDate = null);

    // One monthly charge of a plan as it lands on the SOA. Principal only moves debt from the unbilled installment
    // balance onto the SOA; Interest and Fee are new debt.
    public record InstallmentCharge(Guid PlanId, int Number, DateOnly Date, decimal Principal, decimal Interest, decimal Fee, bool IsPreTermination)
    {
        public decimal Total => Principal + Interest + Fee;
    }

    // Where a plan stands at a given date.
    public class InstallmentPlanPosition
    {
        public Guid PlanId { get; init; }
        public string Status { get; init; } = string.Empty;
        // Converted on or before the card's initial balance date: part of the starting debt, not a conversion in any period.
        public bool IsPreExisting { get; init; }
        public int ChargeCount { get; init; }
        public int BilledCount { get; init; }
        public int RemainingCount { get; init; }
        public decimal PrincipalBilled { get; init; }
        public decimal InterestBilled { get; init; }
        // Principal not yet charged to the SOA; part of the total debt.
        public decimal UnbilledPrincipal { get; init; }
        // Interest and fees still to be charged; not debt yet.
        public decimal RemainingInterest { get; init; }
        // Everything still to be charged to the SOA for this plan.
        public decimal RemainingObligation => UnbilledPrincipal + RemainingInterest;
        public decimal TotalInterest { get; init; }
        public DateOnly? NextBillingDate { get; init; }
        public DateOnly? LastBillingDate { get; init; }
    }

    // The monthly schedule of an installment plan. Every installment figure in the tracker comes from here.
    public static class CreditCardInstallmentCalculator
    {
        // The principal is split evenly, the last charge taking the rounding; each charge's interest is the rest of the
        // monthly amortization, so the charges always add up to TermMonths x MonthlyAmortization (+ the fee).
        // A pre-terminated plan stops at its pre-termination date with one charge of the principal not yet billed.
        public static List<InstallmentCharge> Schedule(LedgerInstallmentPlan plan)
        {
            var charges = new List<InstallmentCharge>();
            if (plan.TermMonths <= 0) return charges;

            var principalEach = Math.Round(plan.ConvertedAmount / plan.TermMonths, 2, MidpointRounding.AwayFromZero);
            var principalBilled = 0m;

            for (var number = 1; number <= plan.TermMonths; number++)
            {
                var date = plan.FirstBillingDate.AddMonths(number - 1);
                if (plan.PreTerminationDate is { } stop && date > stop) break;

                var principal = number == plan.TermMonths ? plan.ConvertedAmount - principalBilled : principalEach;
                charges.Add(new InstallmentCharge(plan.PlanId, number, date, principal, plan.MonthlyAmortization - principal, number == 1 ? plan.ProcessingFee : 0m, false));
                principalBilled += principal;
            }

            if (plan.PreTerminationDate is { } preTermination && principalBilled < plan.ConvertedAmount)
            {
                charges.Add(new InstallmentCharge(plan.PlanId, charges.Count + 1, preTermination, plan.ConvertedAmount - principalBilled, 0m, charges.Count == 0 ? plan.ProcessingFee : 0m, true));
            }

            return charges;
        }

        // Principal converted but not yet charged to the SOA at the end of a date.
        public static decimal UnbilledPrincipal(LedgerInstallmentPlan plan, DateOnly date)
            => UnbilledPrincipal(plan, Schedule(plan), date);

        public static decimal UnbilledPrincipal(LedgerInstallmentPlan plan, IEnumerable<InstallmentCharge> schedule, DateOnly date)
            => plan.ConversionDate > date ? 0m : plan.ConvertedAmount - schedule.Where(x => x.Date <= date).Sum(x => x.Principal);

        public static InstallmentPlanPosition Position(LedgerInstallmentPlan plan, DateOnly asOf, DateOnly initialBalanceDate)
        {
            var schedule = Schedule(plan);
            var billed = schedule.Where(x => x.Date <= asOf).ToList();
            var remaining = schedule.Where(x => x.Date > asOf).ToList();

            var status = remaining.Count > 0
                ? InstallmentPlanStatus.Active
                : plan.PreTerminationDate != null && schedule.Any(x => x.IsPreTermination)
                    ? InstallmentPlanStatus.PreTerminated
                    : InstallmentPlanStatus.Completed;

            return new InstallmentPlanPosition
            {
                PlanId = plan.PlanId,
                Status = status,
                IsPreExisting = plan.ConversionDate <= initialBalanceDate,
                ChargeCount = schedule.Count,
                BilledCount = billed.Count,
                RemainingCount = remaining.Count,
                PrincipalBilled = billed.Sum(x => x.Principal),
                InterestBilled = billed.Sum(x => x.Interest + x.Fee),
                UnbilledPrincipal = UnbilledPrincipal(plan, schedule, asOf),
                RemainingInterest = remaining.Sum(x => x.Interest + x.Fee),
                TotalInterest = schedule.Sum(x => x.Interest + x.Fee),
                NextBillingDate = remaining.FirstOrDefault()?.Date,
                LastBillingDate = schedule.LastOrDefault()?.Date
            };
        }

        public static LedgerInstallmentPlan ToLedger(Domain.Entities.CreditCardInstallmentPlan plan)
            => new(plan.CreditCardInstallmentPlanId, plan.ConversionDate, plan.ConvertedAmount, plan.TermMonths, plan.MonthlyAmortization, plan.ProcessingFee, plan.FirstBillingDate, plan.PreTerminationDate);
    }
}
