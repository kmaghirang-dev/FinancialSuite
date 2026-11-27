using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Exceptions;

namespace FinancialSuite.Application.Loan.Calculations
{
    // Keeps a loan's stored allocation consistent. Called after every change to a loan, its payments, deductions
    // or adjustments.
    public static class LoanAllocator
    {
        public const string SystemActor = "LoanAdvanceJob";

        // 1. Splits every payment into AppliedAmount and AdvanceAmount, and checks the advance never goes below zero.
        // 2. Covers due months that are still short from available advance (auto-deduct types, or when forced).
        // 3. Sets the status from the remaining balance.
        // Returns the deductions it created; the caller adds them to the repository.
        public static List<Domain.Entities.LoanAdvanceDeduction> Recalculate(Domain.Entities.Loan loan, DateOnly today, string actor, bool forceApplyAdvance = false)
        {
            Allocate(loan);
            var created = ApplyDueAdvances(loan, today, actor, forceApplyAdvance);
            UpdateStatus(loan);
            return created;
        }

        // Months are filled in order of payment: advance already used for a month counts first, then each payment
        // covers what is left of its month and the excess becomes advance. Deterministic, so it can be re-run safely.
        public static void Allocate(Domain.Entities.Loan loan)
        {
            var covered = new Dictionary<int, decimal>();

            foreach (var group in loan.AdvanceDeductions.Where(x => !x.IsReversed).GroupBy(x => x.PeriodNumber))
            {
                var used = group.Sum(x => x.Amount);
                if (group.Key > loan.TermMonths || used > LoanTerms.RequiredFor(loan, group.Key))
                    throw new ConflictException($"Month {group.Key} has more advance applied than it now requires. Reverse its advance deductions first.");
                covered[group.Key] = used;
            }

            foreach (var payment in OrderedPayments(loan))
            {
                if (payment.PeriodNumber < 1 || payment.PeriodNumber > loan.TermMonths)
                    throw new ConflictException($"A payment is recorded for month {payment.PeriodNumber}, which is outside the {loan.TermMonths}-month term.");

                var already = covered.GetValueOrDefault(payment.PeriodNumber);
                var capacity = Math.Max(0, LoanTerms.RequiredFor(loan, payment.PeriodNumber) - already);
                payment.AppliedAmount = Math.Min(payment.Amount, capacity);
                payment.AdvanceAmount = payment.Amount - payment.AppliedAmount;
                covered[payment.PeriodNumber] = already + payment.AppliedAmount;
            }

            var timeline = Timeline(loan);
            foreach (var date in timeline.Keys)
            {
                var balance = BalanceOn(timeline, date);
                if (balance < 0)
                    throw new ConflictException($"On {date:MMM d, yyyy} the advance would be {balance:N2}: more was withdrawn or used than had been paid ahead by then. Reverse advance deductions or change the withdrawals first.");
            }
        }

        // Oldest month first. A month is covered on its due date, or on a later date when advance only arrived then,
        // and never with advance a later withdrawal or deduction still needs. A month that has a reversed deduction
        // is left alone unless forced, so a reversal is not undone by the next automatic run.
        public static List<Domain.Entities.LoanAdvanceDeduction> ApplyDueAdvances(Domain.Entities.Loan loan, DateOnly today, string actor, bool force)
        {
            var created = new List<Domain.Entities.LoanAdvanceDeduction>();
            var autoDeduct = loan.LoanType?.SupportsAutoDeduction ?? false;
            if (!loan.IsActive || loan.Status == LoanStatuses.Inactive) return created;
            if (!force && !autoDeduct) return created;

            var timeline = Timeline(loan);
            // Dates on which advance arrived; a month that was short on its due date can be covered on one of these.
            var arrivals = loan.Payments.Where(x => x.AdvanceAmount > 0).Select(x => x.PaymentDate)
                .Concat(loan.AdvanceAdjustments.Where(x => x.Type == LoanAdjustmentTypes.Deposit).Select(x => x.AdjustmentDate))
                .Where(x => x <= today)
                .Distinct()
                .Order()
                .ToList();

            var now = DateTime.Now;
            for (var period = 1; period <= loan.TermMonths; period++)
            {
                var dueDate = LoanTerms.DueDate(loan, period);
                if (dueDate > today) break;
                if (!force && loan.AdvanceDeductions.Any(x => x.IsReversed && x.PeriodNumber == period)) continue;

                var shortfall = LoanTerms.RequiredFor(loan, period)
                                - loan.Payments.Where(x => x.PeriodNumber == period).Sum(x => x.AppliedAmount)
                                - loan.AdvanceDeductions.Where(x => !x.IsReversed && x.PeriodNumber == period).Sum(x => x.Amount);
                if (shortfall <= 0) continue;

                foreach (var date in arrivals.Where(x => x > dueDate).Prepend(dueDate))
                {
                    var amount = Math.Min(shortfall, AvailableFrom(timeline, date));
                    if (amount <= 0) continue;

                    var deduction = new Domain.Entities.LoanAdvanceDeduction
                    {
                        LoanAdvanceDeductionId = Guid.NewGuid(),
                        LoanId = loan.LoanId,
                        PeriodNumber = period,
                        Amount = amount,
                        DeductionDate = date,
                        CreatedBy = loan.CreatedBy,
                        DateCreated = now,
                        UpdatedBy = actor,
                        DateUpdated = now
                    };

                    loan.AdvanceDeductions.Add(deduction);
                    created.Add(deduction);
                    timeline[date] = timeline.GetValueOrDefault(date) - amount;
                    shortfall -= amount;
                    if (shortfall <= 0) break;
                }
            }

            return created;
        }

        // Inactive is the user's choice and is kept; otherwise the balance decides.
        public static void UpdateStatus(Domain.Entities.Loan loan)
        {
            if (loan.Status == LoanStatuses.Inactive) return;
            loan.Status = RemainingBalance(loan) <= 0 ? LoanStatuses.FullyPaid : LoanStatuses.Active;
        }

        public static decimal RemainingBalance(Domain.Entities.Loan loan)
            => loan.TotalAmount
               - loan.Payments.Sum(x => x.AppliedAmount)
               - loan.AdvanceDeductions.Where(x => !x.IsReversed).Sum(x => x.Amount);

        // Advance not yet used: excess payments + deposits - withdrawals - advance used, up to and including asOf.
        public static decimal AdvanceBalance(Domain.Entities.Loan loan, DateOnly? asOf = null)
        {
            var timeline = Timeline(loan);
            return BalanceOn(timeline, asOf ?? DateOnly.MaxValue);
        }

        public static decimal Deposited(Domain.Entities.Loan loan)
            => loan.AdvanceAdjustments.Where(x => x.Type == LoanAdjustmentTypes.Deposit).Sum(x => x.Amount);

        public static decimal Withdrawn(Domain.Entities.Loan loan)
            => loan.AdvanceAdjustments.Where(x => x.Type == LoanAdjustmentTypes.Withdrawal).Sum(x => x.Amount);

        public static IEnumerable<Domain.Entities.LoanPayment> OrderedPayments(Domain.Entities.Loan loan)
            => loan.Payments
                .OrderBy(x => x.PaymentDate)
                .ThenBy(x => x.DateCreated)
                .ThenBy(x => x.LoanPaymentId);

        // Net change to the advance on each date. Everything on the same day counts together.
        private static SortedDictionary<DateOnly, decimal> Timeline(Domain.Entities.Loan loan)
        {
            var timeline = new SortedDictionary<DateOnly, decimal>();
            void Add(DateOnly date, decimal amount) => timeline[date] = timeline.GetValueOrDefault(date) + amount;

            foreach (var payment in loan.Payments.Where(x => x.AdvanceAmount != 0)) Add(payment.PaymentDate, payment.AdvanceAmount);
            foreach (var adjustment in loan.AdvanceAdjustments)
                Add(adjustment.AdjustmentDate, adjustment.Type == LoanAdjustmentTypes.Deposit ? adjustment.Amount : -adjustment.Amount);
            foreach (var deduction in loan.AdvanceDeductions.Where(x => !x.IsReversed)) Add(deduction.DeductionDate, -deduction.Amount);

            return timeline;
        }

        private static decimal BalanceOn(SortedDictionary<DateOnly, decimal> timeline, DateOnly date)
            => timeline.Where(x => x.Key <= date).Sum(x => x.Value);

        // The most that can be taken on this date without the balance going below zero then or on any later date.
        private static decimal AvailableFrom(SortedDictionary<DateOnly, decimal> timeline, DateOnly date)
        {
            var balance = BalanceOn(timeline, date);
            var lowest = balance;
            foreach (var change in timeline.Where(x => x.Key > date))
            {
                balance += change.Value;
                lowest = Math.Min(lowest, balance);
            }

            return Math.Max(0, lowest);
        }
    }
}
