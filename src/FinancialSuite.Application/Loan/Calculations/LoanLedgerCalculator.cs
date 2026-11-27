using FinancialSuite.Domain.Constants;


namespace FinancialSuite.Application.Loan.Calculations
{
    public static class LoanPeriodStatuses
    {
        public const string Paid = "Paid";
        public const string Overpaid = "Overpaid";
        public const string CoveredByAdvance = "CoveredByAdvance";
        public const string Underpaid = "Underpaid";
        public const string NotPaid = "NotPaid";
        public const string Upcoming = "Upcoming";
    }

    // One month of the loan term.
    public class LoanPeriod
    {
        public int PeriodNumber { get; set; }
        public DateOnly DueDate { get; set; }
        public decimal Required { get; set; }
        // Full amounts of the payments recorded for this month, including any excess that became advance.
        public decimal CashPaid { get; set; }
        public decimal CashApplied { get; set; }
        public decimal AdvanceAdded { get; set; }
        public decimal AdvanceUsed { get; set; }
        // Withdrawals from and deposits to the advance dated after the previous month's due date, up to this one's.
        public decimal Withdrawn { get; set; }
        public decimal Deposited { get; set; }
        // CashPaid + AdvanceUsed - Required: positive = paid extra, negative = still owed. Null for an untouched future month.
        public decimal? Difference { get; set; }
        public decimal StillDue { get; set; }
        // Advance not yet used, as of this month's due date (or today for future months).
        public decimal AdvanceBalance { get; set; }
        public string Status { get; set; } = string.Empty;
        public bool IsDue { get; set; }
        // The next month to come due (on or after today).
        public bool IsCurrent { get; set; }
    }

    public class LoanLedger
    {
        public IReadOnlyList<LoanPeriod> Periods { get; set; } = [];
        public decimal FinalAmortization { get; set; }
        public DateOnly FirstDueDate { get; set; }
        public DateOnly LastDueDate { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal TotalApplied { get; set; }
        public decimal TotalAdvanceUsed { get; set; }
        public decimal TotalWithdrawn { get; set; }
        public decimal TotalDeposited { get; set; }
        public decimal AdvanceBalance { get; set; }
        public decimal RemainingBalance { get; set; }
        public int MonthsPaid { get; set; }
        public int RemainingMonths { get; set; }
        public decimal ProgressPercent { get; set; }
        public decimal AmountPaidPercent { get; set; }
        // How many unpaid months, in order, the advance balance would fully cover, and what is left after them.
        public int MonthsInAdvance { get; set; }
        public decimal AdvanceLeftover { get; set; }
        public decimal RequiredToDate { get; set; }
        // TotalPaid + TotalDeposited - TotalWithdrawn - RequiredToDate: positive = ahead, negative = behind.
        public decimal AheadBehind { get; set; }
        public decimal OverdueAmount { get; set; }
        public int OverdueMonths { get; set; }
        public LoanPeriod? NextDue { get; set; }
        public int DurationBracket { get; set; }
    }

    public static class LoanLedgerCalculator
    {
        public static LoanLedger Calculate(Domain.Entities.Loan loan, DateOnly today)
        {
            var activeDeductions = loan.AdvanceDeductions.Where(x => !x.IsReversed).ToList();
            var periods = new List<LoanPeriod>();

            for (var number = 1; number <= loan.TermMonths; number++)
            {
                var payments = loan.Payments.Where(x => x.PeriodNumber == number).ToList();
                var period = new LoanPeriod
                {
                    PeriodNumber = number,
                    DueDate = LoanTerms.DueDate(loan, number),
                    Required = LoanTerms.RequiredFor(loan, number),
                    CashPaid = payments.Sum(x => x.Amount),
                    CashApplied = payments.Sum(x => x.AppliedAmount),
                    AdvanceAdded = payments.Sum(x => x.AdvanceAmount),
                    AdvanceUsed = activeDeductions.Where(x => x.PeriodNumber == number).Sum(x => x.Amount)
                };

                period.IsDue = period.DueDate <= today;
                period.StillDue = Math.Max(0, period.Required - period.CashApplied - period.AdvanceUsed);
                period.Difference = !period.IsDue && period.CashPaid == 0 && period.AdvanceUsed == 0
                    ? null
                    : period.CashPaid + period.AdvanceUsed - period.Required;

                var after = number == 1 ? DateOnly.MinValue : periods[^1].DueDate;
                var adjustments = loan.AdvanceAdjustments.Where(x => x.AdjustmentDate > after && x.AdjustmentDate <= period.DueDate).ToList();
                period.Withdrawn = adjustments.Where(x => x.Type == LoanAdjustmentTypes.Withdrawal).Sum(x => x.Amount);
                period.Deposited = adjustments.Where(x => x.Type == LoanAdjustmentTypes.Deposit).Sum(x => x.Amount);
                period.Status = StatusOf(period);

                var asOf = period.IsDue ? period.DueDate : today;
                period.AdvanceBalance = Math.Max(0, LoanAllocator.AdvanceBalance(loan, asOf));

                periods.Add(period);
            }

            var current = periods.FirstOrDefault(x => x.DueDate >= today);
            if (current != null) current.IsCurrent = true;

            var ledger = new LoanLedger
            {
                Periods = periods,
                FinalAmortization = LoanTerms.FinalAmortization(loan.TotalAmount, loan.MonthlyAmortization, loan.TermMonths),
                FirstDueDate = LoanTerms.DueDate(loan, 1),
                LastDueDate = LoanTerms.DueDate(loan, loan.TermMonths),
                TotalPaid = loan.Payments.Sum(x => x.Amount),
                TotalApplied = loan.Payments.Sum(x => x.AppliedAmount),
                TotalAdvanceUsed = activeDeductions.Sum(x => x.Amount),
                TotalWithdrawn = LoanAllocator.Withdrawn(loan),
                TotalDeposited = LoanAllocator.Deposited(loan),
                DurationBracket = LoanTerms.DurationBracket(loan.TermMonths)
            };

            ledger.AdvanceBalance = LoanAllocator.AdvanceBalance(loan);
            ledger.RemainingBalance = Math.Max(0, loan.TotalAmount - ledger.TotalApplied - ledger.TotalAdvanceUsed);
            ledger.MonthsPaid = periods.Count(x => x.StillDue == 0);
            ledger.RemainingMonths = loan.TermMonths - ledger.MonthsPaid;
            ledger.ProgressPercent = loan.TermMonths == 0 ? 0 : Math.Round(ledger.MonthsPaid * 100m / loan.TermMonths, 2);
            ledger.AmountPaidPercent = loan.TotalAmount == 0 ? 0 : Math.Round((loan.TotalAmount - ledger.RemainingBalance) * 100m / loan.TotalAmount, 2);

            var advance = ledger.AdvanceBalance;
            foreach (var period in periods.Where(x => x.StillDue > 0))
            {
                if (advance < period.StillDue) break;
                advance -= period.StillDue;
                ledger.MonthsInAdvance++;
            }
            ledger.AdvanceLeftover = advance;

            var due = periods.Where(x => x.IsDue).ToList();
            ledger.RequiredToDate = due.Sum(x => x.Required);
            ledger.AheadBehind = ledger.TotalPaid + ledger.TotalDeposited - ledger.TotalWithdrawn - ledger.RequiredToDate;
            ledger.OverdueAmount = due.Sum(x => x.StillDue);
            ledger.OverdueMonths = due.Count(x => x.StillDue > 0);
            ledger.NextDue = periods.FirstOrDefault(x => x.StillDue > 0);

            return ledger;
        }

        // The first month not yet fully covered: the default month for a new payment.
        public static int NextUnpaidPeriod(Domain.Entities.Loan loan)
        {
            for (var number = 1; number <= loan.TermMonths; number++)
            {
                var covered = loan.Payments.Where(x => x.PeriodNumber == number).Sum(x => x.AppliedAmount)
                              + loan.AdvanceDeductions.Where(x => !x.IsReversed && x.PeriodNumber == number).Sum(x => x.Amount);
                if (covered < LoanTerms.RequiredFor(loan, number)) return number;
            }

            return loan.TermMonths;
        }

        private static string StatusOf(LoanPeriod period)
        {
            if (period.StillDue == 0)
            {
                // Overpaid only when the month's extra still grows the advance after that month's withdrawals and deposits.
                if (period.AdvanceAdded > 0 && period.AdvanceAdded + period.Deposited > period.Withdrawn) return LoanPeriodStatuses.Overpaid;
                if (period.AdvanceUsed > 0 && period.CashPaid == 0) return LoanPeriodStatuses.CoveredByAdvance;
                return LoanPeriodStatuses.Paid;
            }

            if (!period.IsDue) return LoanPeriodStatuses.Upcoming;
            return period.CashApplied + period.AdvanceUsed > 0 ? LoanPeriodStatuses.Underpaid : LoanPeriodStatuses.NotPaid;
        }
    }
}
