namespace FinancialSuite.Application.CreditCard.Calculations
{
    public static class DebtStatus
    {
        public const string Increased = "Increased";
        public const string Decreased = "Decreased";
        public const string NoChange = "No change";

        public static string From(decimal netDebtMovement)
            => netDebtMovement > 0 ? Increased : netDebtMovement < 0 ? Decreased : NoChange;
    }

    // The optional SOA breakdown of a statement. All null = not entered.
    public record StatementBreakdown(decimal? Purchases, decimal? InterestCharges, decimal? Fees, decimal? RefundsAndCredits, decimal? OtherAdjustments)
    {
        public bool HasValues => Purchases != null || InterestCharges != null || Fees != null || RefundsAndCredits != null || OtherAdjustments != null;

        // Purchases + interest + fees + other adjustments - refunds/credits, with blanks as zero.
        public decimal NetCharges => (Purchases ?? 0m) + (InterestCharges ?? 0m) + (Fees ?? 0m) + (OtherAdjustments ?? 0m) - (RefundsAndCredits ?? 0m);
    }

    public record LedgerStatement(Guid StatementId, DateOnly StatementDate, DateOnly PeriodStartDate, DateOnly PeriodEndDate, decimal ClosingBalance, string Notes = "", StatementBreakdown? Breakdown = null);

    // PaysStatementId only says which bill the payment settles (display); PaymentDate decides the period it counts in.
    public record LedgerPayment(Guid PaymentId, DateOnly PaymentDate, decimal Amount, Guid? PaysStatementId = null);

    // The bill a payment settles: a statement, or the initial balance when no statement was cut off before it.
    public record PaidBill(LedgerStatement? Statement, bool PaysInitialBalance, bool IsPicked);

    // A finished statement-to-statement period: both its opening and its closing statement are known.
    //
    // Two views of the same period:
    // - Bank SOA: OpeningBalance, ClosingBalance and NetDebtMovement (the SOA difference). An installment conversion
    //   lowers the SOA without any payment, so this view alone can look like a debt reduction.
    // - Actual debt: AdjustedDebtMovement, the change in total debt (SOA + unbilled installment principal).
    //   Conversions are a reclassification and the principal of monthly installment charges a transfer, so neither
    //   counts; installment interest and fees do. It equals spending + interest + fees + other adjustments
    //   - payments - refunds/credits.
    public class StatementPeriod
    {
        public Guid StatementId { get; init; }
        public DateOnly StatementDate { get; init; }
        public DateOnly PeriodStartDate { get; init; }
        public DateOnly PeriodEndDate { get; init; }
        // The cutoff the period is measured from: the previous statement's PeriodEndDate, or the initial balance date.
        public DateOnly PreviousCutoffDate { get; init; }
        public bool OpensFromInitialBalance { get; init; }
        public decimal OpeningBalance { get; init; }
        public decimal TotalPayments { get; init; }
        public int PaymentCount { get; init; }
        // Debt-increasing charges net of refunds/credits (purchases, interest, fees, installment interest and fees,
        // other adjustments): closing - opening + payments + conversions - installment principal billed.
        // Without installments this is closing - opening + payments.
        public decimal EstimatedNetActivity { get; init; }
        public decimal ClosingBalance { get; init; }
        // Bank SOA difference: closing - opening. Negative means the SOA went down, not necessarily the debt.
        public decimal NetDebtMovement { get; init; }

        // Installment plans converted in this period (reclassified, not paid).
        public decimal InstallmentConversions { get; init; }
        public int InstallmentConversionCount { get; init; }
        // Monthly installment charges dated in this period.
        public decimal InstallmentPrincipalBilled { get; init; }
        public decimal InstallmentInterestBilled { get; init; }
        public decimal InstallmentFeesBilled { get; init; }
        public int InstallmentChargeCount { get; init; }

        // Change in total debt: NetDebtMovement + conversions - installment principal billed. Positive = debt increased.
        public decimal AdjustedDebtMovement { get; init; }
        // From AdjustedDebtMovement.
        public string DebtStatus { get; init; } = string.Empty;

        // The breakdown entered from the SOA, when there is one. Installment figures are added automatically.
        public bool HasBreakdown { get; init; }
        public decimal? Purchases { get; init; }
        public decimal? InterestCharges { get; init; }
        public decimal? Fees { get; init; }
        public decimal? RefundsAndCredits { get; init; }
        public decimal? OtherAdjustments { get; init; }
        // EstimatedNetActivity minus what the breakdown (plus installment interest and fees) explains. Zero = the
        // breakdown matches the SOA; null when no breakdown was entered.
        public decimal? ReconciliationDifference { get; init; }

        // At the period's cutoff.
        public decimal InstallmentBalance { get; init; }
        public decimal TotalDebt { get; init; }

        // Payments made to settle this statement (picked, or the next payments after its cutoff by default).
        // Display only: they count toward the period they were posted in, usually the next one.
        public decimal PaidTowardStatement { get; init; }
        public int PaidTowardStatementCount { get; init; }
        // Installment conversions taken from this statement's balance (converted after its cutoff, before the next
        // statement's): that part of the bill moved to installments instead of being paid.
        public decimal ConvertedFromStatement { get; init; }
        // From the card's payment due day; null when it isn't set.
        public DateOnly? DueDate { get; init; }
        // Closing balance - paid - converted, not below zero, on the latest statement only. On an older statement the
        // unpaid part is already inside the next statement's balance, so it is CarriedToNextStatement instead and is
        // never counted twice as "left to pay".
        public decimal AmountLeftToPay { get; init; }
        public decimal CarriedToNextStatement { get; init; }
        public bool IsFullyPaid { get; init; }

        // The latest statement is the baseline of the open period that follows it.
        public bool IsLatest { get; init; }
        public string Notes { get; init; } = string.Empty;
    }

    // The period after the latest statement (or after the initial balance when no statement exists yet).
    // Its new purchases are unknown until the next statement is recorded.
    public class OpenPeriod
    {
        public DateOnly SinceDate { get; init; }
        public Guid? LatestStatementId { get; init; }
        public decimal OpeningBalance { get; init; }
        public decimal PaymentsSoFar { get; init; }
        public int PaymentCount { get; init; }
        public decimal InstallmentConversionsSoFar { get; init; }
        public decimal InstallmentChargesSoFar { get; init; }
        // Opening balance - payments - conversions + installment charges dated since; new purchases are not known yet.
        public decimal CurrentOutstanding { get; init; }
        public decimal InstallmentBalance { get; init; }
        public decimal TotalDebt => CurrentOutstanding + InstallmentBalance;
        // Change in total debt so far: installment interest and fees minus payments.
        public decimal AdjustedDebtMovementSoFar { get; init; }
    }

    public class CreditCardLedger
    {
        public decimal InitialBalance { get; init; }
        public DateOnly InitialBalanceDate { get; init; }
        // Unbilled principal of plans converted on or before the initial balance date.
        public decimal InitialInstallmentBalance { get; init; }
        public decimal InitialTotalDebt => InitialBalance + InitialInstallmentBalance;
        public IReadOnlyList<StatementPeriod> Periods { get; init; } = [];
        public OpenPeriod OpenPeriod { get; init; } = new();
        // Payments on or before the initial balance date are already part of the initial balance and are not counted.
        public IReadOnlyList<LedgerPayment> CountedPayments { get; init; } = [];
        // Plans converted after the initial balance date, up to today.
        public IReadOnlyList<LedgerInstallmentPlan> CountedConversions { get; init; } = [];
        public IReadOnlyList<InstallmentPlanPosition> InstallmentPlans { get; init; } = [];
        // Payments that settle the initial balance (made before any later statement was cut off).
        public decimal PaidTowardInitialBalance { get; init; }
        public decimal ConvertedFromInitialBalance { get; init; }
        // Card balance today, without the unbilled installment balance.
        public decimal CurrentOutstanding => OpenPeriod.CurrentOutstanding;
        public decimal InstallmentBalance => OpenPeriod.InstallmentBalance;
        public decimal CurrentTotalDebt => OpenPeriod.TotalDebt;
        // Installment principal, interest and fees still to be charged.
        public decimal RemainingInstallmentObligation => InstallmentPlans.Sum(x => x.RemainingObligation);
        public decimal LatestStatementBalance => OpenPeriod.OpeningBalance;
        // Positive = total debt reduced since the initial balance. Conversions do not count as a reduction.
        public decimal DebtReduction => InitialTotalDebt - CurrentTotalDebt;
        public decimal? DebtReductionPercent => CreditCardDebtCalculator.Percent(DebtReduction, InitialTotalDebt);
    }

    // Statement-to-statement debt calculations. Every figure shown in the Credit Card Tracker comes from here,
    // so the overview, statement history, payments and charts always agree.
    public static class CreditCardDebtCalculator
    {
        public static CreditCardLedger Calculate(
            decimal initialBalance,
            DateOnly initialBalanceDate,
            IEnumerable<LedgerStatement> statements,
            IEnumerable<LedgerPayment> payments,
            IEnumerable<LedgerInstallmentPlan>? installmentPlans = null,
            DateOnly? today = null,
            int? paymentDueDay = null)
        {
            var asOf = today ?? DateOnly.FromDateTime(DateTime.Today);
            var orderedStatements = statements.OrderBy(x => x.PeriodEndDate).ToList();
            var countedPayments = payments
                .Where(x => x.PaymentDate > initialBalanceDate)
                .OrderBy(x => x.PaymentDate)
                .ToList();

            var plans = (installmentPlans ?? []).OrderBy(x => x.ConversionDate).ToList();
            var schedules = plans.ToDictionary(x => x.PlanId, CreditCardInstallmentCalculator.Schedule);
            // Conversions and charges on or before the initial balance date are already in the initial balance.
            var countedConversions = plans.Where(x => x.ConversionDate > initialBalanceDate).ToList();
            var countedCharges = schedules.Values
                .SelectMany(x => x)
                .Where(x => x.Date > initialBalanceDate)
                .OrderBy(x => x.Date)
                .ToList();

            decimal InstallmentBalanceAt(DateOnly date)
                => plans.Sum(plan => CreditCardInstallmentCalculator.UnbilledPrincipal(plan, schedules[plan.PlanId], date));

            var paidBills = countedPayments.Select(payment => (Payment: payment, Bill: FindBillPaidBy(payment, initialBalanceDate, orderedStatements))).ToList();
            // A conversion comes out of the latest statement cut off before it (or the initial balance), like an untagged payment.
            var convertedBills = countedConversions
                .Select(plan => (Plan: plan, Bill: FindBillPaidBy(new LedgerPayment(plan.PlanId, plan.ConversionDate, plan.ConvertedAmount), initialBalanceDate, orderedStatements)))
                .ToList();

            var periods = new List<StatementPeriod>();
            var cutoff = initialBalanceDate;
            var balance = initialBalance;

            for (var i = 0; i < orderedStatements.Count; i++)
            {
                var statement = orderedStatements[i];
                var periodPayments = PaymentsBetween(countedPayments, cutoff, statement.PeriodEndDate);
                var totalPayments = periodPayments.Sum(x => x.Amount);
                var conversions = countedConversions.Where(x => x.ConversionDate > cutoff && x.ConversionDate <= statement.PeriodEndDate).ToList();
                var charges = countedCharges.Where(x => x.Date > cutoff && x.Date <= statement.PeriodEndDate).ToList();

                var converted = conversions.Sum(x => x.ConvertedAmount);
                var principalBilled = charges.Sum(x => x.Principal);
                var interestBilled = charges.Sum(x => x.Interest);
                var feesBilled = charges.Sum(x => x.Fee);

                var movement = statement.ClosingBalance - balance;
                var adjusted = AdjustedDebtMovement(movement, converted, principalBilled);
                var netActivity = EstimatedNetActivity(balance, statement.ClosingBalance, totalPayments, converted, principalBilled);
                var breakdown = statement.Breakdown is { HasValues: true } entered ? entered : null;
                var installmentBalance = InstallmentBalanceAt(statement.PeriodEndDate);
                var paidToward = paidBills.Where(x => x.Bill.Statement?.StatementId == statement.StatementId).ToList();
                var paidAmount = paidToward.Sum(x => x.Payment.Amount);
                var convertedFrom = convertedBills.Where(x => x.Bill.Statement?.StatementId == statement.StatementId).Sum(x => x.Plan.ConvertedAmount);
                var unsettled = Math.Max(statement.ClosingBalance - paidAmount - convertedFrom, 0m);
                var isLatest = i == orderedStatements.Count - 1;

                periods.Add(new StatementPeriod
                {
                    StatementId = statement.StatementId,
                    StatementDate = statement.StatementDate,
                    PeriodStartDate = cutoff.AddDays(1),
                    PeriodEndDate = statement.PeriodEndDate,
                    PreviousCutoffDate = cutoff,
                    OpensFromInitialBalance = i == 0,
                    OpeningBalance = balance,
                    TotalPayments = totalPayments,
                    PaymentCount = periodPayments.Count,
                    EstimatedNetActivity = netActivity,
                    ClosingBalance = statement.ClosingBalance,
                    NetDebtMovement = movement,
                    InstallmentConversions = converted,
                    InstallmentConversionCount = conversions.Count,
                    InstallmentPrincipalBilled = principalBilled,
                    InstallmentInterestBilled = interestBilled,
                    InstallmentFeesBilled = feesBilled,
                    InstallmentChargeCount = charges.Count,
                    AdjustedDebtMovement = adjusted,
                    DebtStatus = DebtStatus.From(adjusted),
                    HasBreakdown = breakdown != null,
                    Purchases = breakdown?.Purchases,
                    InterestCharges = breakdown?.InterestCharges,
                    Fees = breakdown?.Fees,
                    RefundsAndCredits = breakdown?.RefundsAndCredits,
                    OtherAdjustments = breakdown?.OtherAdjustments,
                    ReconciliationDifference = breakdown == null ? null : netActivity - (breakdown.NetCharges + interestBilled + feesBilled),
                    InstallmentBalance = installmentBalance,
                    TotalDebt = statement.ClosingBalance + installmentBalance,
                    PaidTowardStatement = paidAmount,
                    PaidTowardStatementCount = paidToward.Count,
                    ConvertedFromStatement = convertedFrom,
                    DueDate = DueDate(statement.StatementDate, paymentDueDay),
                    AmountLeftToPay = isLatest ? unsettled : 0m,
                    CarriedToNextStatement = isLatest ? 0m : unsettled,
                    IsFullyPaid = paidAmount + convertedFrom >= statement.ClosingBalance,
                    IsLatest = isLatest,
                    Notes = statement.Notes
                });

                cutoff = statement.PeriodEndDate;
                balance = statement.ClosingBalance;
            }

            var openPayments = countedPayments.Where(x => x.PaymentDate > cutoff).ToList();
            var paymentsSoFar = openPayments.Sum(x => x.Amount);
            var openConversions = countedConversions.Where(x => x.ConversionDate > cutoff && x.ConversionDate <= asOf).Sum(x => x.ConvertedAmount);
            var openCharges = countedCharges.Where(x => x.Date > cutoff && x.Date <= asOf).ToList();
            var outstanding = balance - paymentsSoFar - openConversions + openCharges.Sum(x => x.Total);

            return new CreditCardLedger
            {
                InitialBalance = initialBalance,
                InitialBalanceDate = initialBalanceDate,
                InitialInstallmentBalance = InstallmentBalanceAt(initialBalanceDate),
                Periods = periods,
                CountedPayments = countedPayments,
                CountedConversions = countedConversions.Where(x => x.ConversionDate <= asOf).ToList(),
                InstallmentPlans = plans.Select(plan => CreditCardInstallmentCalculator.Position(plan, asOf, initialBalanceDate)).ToList(),
                PaidTowardInitialBalance = paidBills.Where(x => x.Bill.PaysInitialBalance).Sum(x => x.Payment.Amount),
                ConvertedFromInitialBalance = convertedBills.Where(x => x.Bill.PaysInitialBalance).Sum(x => x.Plan.ConvertedAmount),
                OpenPeriod = new OpenPeriod
                {
                    SinceDate = cutoff,
                    LatestStatementId = orderedStatements.LastOrDefault()?.StatementId,
                    OpeningBalance = balance,
                    PaymentsSoFar = paymentsSoFar,
                    PaymentCount = openPayments.Count,
                    InstallmentConversionsSoFar = openConversions,
                    InstallmentChargesSoFar = openCharges.Sum(x => x.Total),
                    CurrentOutstanding = outstanding,
                    InstallmentBalance = InstallmentBalanceAt(asOf),
                    AdjustedDebtMovementSoFar = AdjustedDebtMovement(outstanding - balance, openConversions, openCharges.Sum(x => x.Principal))
                }
            };
        }

        public static CreditCardLedger Calculate(Domain.Entities.CreditCard card, DateOnly? today = null)
            => Calculate(
                card.InitialBalance,
                card.InitialBalanceDate,
                card.Statements.Select(ToLedger),
                card.Payments.Select(ToLedger),
                card.InstallmentPlans.Select(CreditCardInstallmentCalculator.ToLedger),
                today,
                card.PaymentDueDay);

        // Next statement closing - previous statement closing + payments made between the two statements, with
        // installment conversions added back and installment principal billed taken out (both only move debt).
        public static decimal EstimatedNetActivity(decimal previousClosingBalance, decimal closingBalance, decimal paymentsBetween, decimal conversions = 0m, decimal installmentPrincipalBilled = 0m)
            => closingBalance - previousClosingBalance + paymentsBetween + conversions - installmentPrincipalBilled;

        // SOA difference corrected for installment reclassifications: the change in total debt.
        public static decimal AdjustedDebtMovement(decimal soaDifference, decimal conversions, decimal installmentPrincipalBilled)
            => soaDifference + conversions - installmentPrincipalBilled;

        // The statement period a payment counts toward: the first statement whose cutoff is on or after the payment date.
        // Null means the open period (no statement covers it yet) or a payment on or before the initial balance date.
        public static LedgerStatement? FindStatementFor(DateOnly paymentDate, DateOnly initialBalanceDate, IEnumerable<LedgerStatement> statements)
            => paymentDate <= initialBalanceDate
                ? null
                : statements.OrderBy(x => x.PeriodEndDate).FirstOrDefault(x => x.PeriodEndDate >= paymentDate);

        // The bill a payment settles: the statement picked for it, otherwise the latest statement cut off before the
        // payment date, otherwise the initial balance. Never affects which period the payment counts toward.
        public static PaidBill FindBillPaidBy(LedgerPayment payment, DateOnly initialBalanceDate, IEnumerable<LedgerStatement> statements)
        {
            var ordered = statements.OrderBy(x => x.PeriodEndDate).ToList();
            if (payment.PaysStatementId is { } picked && ordered.FirstOrDefault(x => x.StatementId == picked) is { } pickedStatement)
                return new PaidBill(pickedStatement, false, true);

            var latestBefore = ordered.LastOrDefault(x => x.PeriodEndDate < payment.PaymentDate);
            return latestBefore != null
                ? new PaidBill(latestBefore, false, false)
                : new PaidBill(null, payment.PaymentDate > initialBalanceDate, false);
        }

        // Keeps the stored derived fields of every statement in step with the one before it: OpeningBalance is the
        // previous closing balance (the initial balance for the first) and PeriodStartDate the day after the previous
        // cutoff (after the initial balance date for the first). Call after any statement is added, changed or removed,
        // or the card's initial balance or its date changes. Returns true when a value changed.
        public static bool SyncPeriods(decimal initialBalance, DateOnly initialBalanceDate, IEnumerable<Domain.Entities.CreditCardStatement> statements)
        {
            var changed = false;
            var balance = initialBalance;
            var cutoff = initialBalanceDate;
            foreach (var statement in statements.OrderBy(x => x.PeriodEndDate))
            {
                if (statement.OpeningBalance != balance)
                {
                    statement.OpeningBalance = balance;
                    changed = true;
                }
                if (statement.PeriodStartDate != cutoff.AddDays(1))
                {
                    statement.PeriodStartDate = cutoff.AddDays(1);
                    changed = true;
                }
                balance = statement.ClosingBalance;
                cutoff = statement.PeriodEndDate;
            }
            return changed;
        }

        // The first day after the statement date that falls on the card's due day (clamped to short months).
        // Null when the card has no due day set.
        public static DateOnly? DueDate(DateOnly statementDate, int? paymentDueDay)
        {
            if (paymentDueDay is not { } day) return null;
            static DateOnly On(int year, int month, int day) => new(year, month, Math.Min(day, DateTime.DaysInMonth(year, month)));
            var thisMonth = On(statementDate.Year, statementDate.Month, day);
            if (thisMonth > statementDate) return thisMonth;
            var next = statementDate.AddMonths(1);
            return On(next.Year, next.Month, day);
        }

        public static decimal? Percent(decimal part, decimal whole)
            => whole > 0 ? Math.Round(part / whole * 100, 2, MidpointRounding.AwayFromZero) : null;

        public static LedgerStatement ToLedger(Domain.Entities.CreditCardStatement statement)
            => new(statement.CreditCardStatementId, statement.StatementDate, statement.PeriodStartDate, statement.PeriodEndDate, statement.ClosingBalance, statement.Notes,
                new StatementBreakdown(statement.Purchases, statement.InterestCharges, statement.Fees, statement.RefundsAndCredits, statement.OtherAdjustments));

        public static LedgerPayment ToLedger(Domain.Entities.CreditCardPayment payment)
            => new(payment.CreditCardPaymentId, payment.PaymentDate, payment.Amount, payment.PaysStatementId);

        private static List<LedgerPayment> PaymentsBetween(IEnumerable<LedgerPayment> payments, DateOnly afterCutoff, DateOnly upToCutoff)
            => payments.Where(x => x.PaymentDate > afterCutoff && x.PaymentDate <= upToCutoff).ToList();
    }
}
