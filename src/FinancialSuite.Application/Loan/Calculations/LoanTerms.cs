using FinancialSuite.Domain.Constants;

namespace FinancialSuite.Application.Loan.Calculations
{
    public record ResolvedLoanTerms(decimal TotalAmount, decimal MonthlyAmortization, int TermMonths, string TermUnit);

    // Principal only: TotalAmount = MonthlyAmortization x TermMonths, except that the last month absorbs rounding
    // (final = TotalAmount - MonthlyAmortization x (TermMonths - 1), always more than 0 and at most the amortization).
    public static class LoanTerms
    {
        public const int MaxTermMonths = 600;

        public static int ToMonths(int termValue, string termUnit)
            => termUnit == LoanTermUnits.Years ? termValue * 12 : termValue;

        // Whole years are shown in years when the user chose years; anything else is shown in months.
        public static string DisplayUnit(int termMonths, string preferredUnit)
            => preferredUnit == LoanTermUnits.Years && termMonths % 12 == 0 ? LoanTermUnits.Years : LoanTermUnits.Months;

        public static string TermDisplay(int termMonths, string termUnit)
        {
            if (termUnit == LoanTermUnits.Years && termMonths % 12 == 0)
                return termMonths == 12 ? "1 Year" : $"{termMonths / 12} Years";
            return termMonths == 1 ? "1 Month" : $"{termMonths} Months";
        }

        public static decimal FinalAmortization(decimal totalAmount, decimal monthlyAmortization, int termMonths)
            => totalAmount - monthlyAmortization * (termMonths - 1);

        public static decimal RequiredFor(Domain.Entities.Loan loan, int periodNumber)
            => periodNumber == loan.TermMonths
                ? FinalAmortization(loan.TotalAmount, loan.MonthlyAmortization, loan.TermMonths)
                : loan.MonthlyAmortization;

        // Month 1 is due on the first PaymentDueDay on or after StartDate; a day past the end of a month falls on its last day.
        public static DateOnly DueDate(DateOnly startDate, int paymentDueDay, int periodNumber)
        {
            var first = OnDay(startDate.Year, startDate.Month, paymentDueDay);
            var firstMonth = first < startDate ? startDate.AddMonths(1) : startDate;
            var month = new DateOnly(firstMonth.Year, firstMonth.Month, 1).AddMonths(periodNumber - 1);
            return OnDay(month.Year, month.Month, paymentDueDay);
        }

        public static DateOnly DueDate(Domain.Entities.Loan loan, int periodNumber)
            => DueDate(loan.StartDate, loan.PaymentDueDay, periodNumber);

        // 0 = under 1 year, 1..9 = whole years, 10 = 10 years or more. Drives the duration color.
        public static int DurationBracket(int termMonths)
            => termMonths < 12 ? 0 : Math.Min(termMonths / 12, 10);

        // Fills in whichever one of total, amortization and term is missing. Returns an error message instead when
        // more than one is missing or the three do not fit together.
        public static (ResolvedLoanTerms? Terms, string? Error) Resolve(decimal? totalAmount, decimal? monthlyAmortization, int? termValue, string termUnit)
        {
            var missing = (totalAmount == null ? 1 : 0) + (monthlyAmortization == null ? 1 : 0) + (termValue == null ? 1 : 0);
            if (missing > 1)
                return (null, "Enter at least two of total amount, monthly amortization and term.");

            if (totalAmount is <= 0 || monthlyAmortization is <= 0 || termValue is <= 0)
                return (null, "Total amount, monthly amortization and term must be greater than 0.");

            int months;
            decimal total, amortization;

            if (termValue == null)
            {
                total = totalAmount!.Value;
                amortization = monthlyAmortization!.Value;
                var exact = total / amortization;
                if (exact > MaxTermMonths)
                    return (null, $"The term would be longer than {MaxTermMonths} months.");
                months = (int)Math.Ceiling(exact);
            }
            else
            {
                months = ToMonths(termValue.Value, termUnit);
                if (months > MaxTermMonths)
                    return (null, $"The term cannot be longer than {MaxTermMonths} months.");

                if (totalAmount == null)
                {
                    amortization = monthlyAmortization!.Value;
                    total = amortization * months;
                }
                else if (monthlyAmortization == null)
                {
                    total = totalAmount.Value;
                    // Rounded up to the centavo so the last month is the smaller one.
                    amortization = Math.Ceiling(total * 100 / months) / 100;
                }
                else
                {
                    total = totalAmount.Value;
                    amortization = monthlyAmortization.Value;
                }
            }

            var final = FinalAmortization(total, amortization, months);
            if (final <= 0 || final > amortization)
                return (null, $"For {months} months of {amortization:N2}, the total amount must be more than {amortization * (months - 1):N2} and at most {amortization * months:N2}.");

            return (new ResolvedLoanTerms(total, amortization, months, DisplayUnit(months, termUnit)), null);
        }

        private static DateOnly OnDay(int year, int month, int day)
            => new(year, month, Math.Min(day, DateTime.DaysInMonth(year, month)));
    }
}
