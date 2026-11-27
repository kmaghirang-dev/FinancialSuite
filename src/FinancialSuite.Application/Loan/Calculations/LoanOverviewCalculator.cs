using AutoMapper;
using FinancialSuite.Application.Loan.Dtos;
using FinancialSuite.Domain.Constants;

namespace FinancialSuite.Application.Loan.Calculations
{
    public static class LoanOverviewCalculator
    {
        public static LoanOverviewDto Build(IEnumerable<Domain.Entities.Loan> loans, DateOnly month, DateOnly today, IMapper mapper)
        {
            var overview = new LoanOverviewDto { Month = { Month = month.ToString("yyyy-MM") } };
            var summary = overview.Summary;

            foreach (var loan in loans)
            {
                var ledger = LoanLedgerCalculator.Calculate(loan, today);
                overview.Loans.Add(mapper.Map<LoanDto>(loan).WithLedger(loan, ledger));
                if (!loan.IsActive) continue;

                summary.LoanCount++;
                summary.TotalBorrowed += loan.TotalAmount;
                summary.TotalPaid += ledger.TotalPaid;
                summary.TotalRemaining += ledger.RemainingBalance;
                summary.TotalAdvanceBalance += ledger.AdvanceBalance;
                summary.TotalOverdue += ledger.OverdueAmount;
                if (ledger.OverdueAmount > 0) summary.BehindCount++;

                switch (loan.Status)
                {
                    case LoanStatuses.Active:
                        summary.ActiveCount++;
                        summary.MonthlyObligation += ledger.NextDue?.Required ?? loan.MonthlyAmortization;
                        break;
                    case LoanStatuses.FullyPaid:
                        summary.FullyPaidCount++;
                        break;
                    default:
                        summary.InactiveCount++;
                        break;
                }

                foreach (var period in ledger.Periods.Where(x => x.DueDate.Year == month.Year && x.DueDate.Month == month.Month))
                {
                    overview.Month.Rows.Add(new LoanMonthRowDto
                    {
                        LoanId = loan.LoanId,
                        LoanName = loan.Name,
                        DurationBracket = ledger.DurationBracket,
                        PeriodNumber = period.PeriodNumber,
                        TermMonths = loan.TermMonths,
                        DueDate = period.DueDate,
                        Required = period.Required,
                        CashPaid = period.CashPaid,
                        AdvanceUsed = period.AdvanceUsed,
                        Difference = period.Difference,
                        StillDue = period.StillDue,
                        Status = period.Status
                    });
                }
            }

            var rows = overview.Month.Rows;
            rows.Sort((a, b) => a.DueDate.CompareTo(b.DueDate) != 0 ? a.DueDate.CompareTo(b.DueDate) : string.CompareOrdinal(a.LoanName, b.LoanName));
            overview.Month.TotalRequired = rows.Sum(x => x.Required);
            overview.Month.TotalCashPaid = rows.Sum(x => x.CashPaid);
            overview.Month.TotalAdvanceUsed = rows.Sum(x => x.AdvanceUsed);
            overview.Month.TotalStillDue = rows.Sum(x => x.StillDue);

            return overview;
        }
    }
}
