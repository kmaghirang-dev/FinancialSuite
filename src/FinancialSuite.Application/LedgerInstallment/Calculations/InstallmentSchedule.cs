using FinancialSuite.Domain.Exceptions;

namespace FinancialSuite.Application.LedgerInstallment.Calculations
{
    // Which months an installment change touches.
    public static class InstallmentAmountScopes
    {
        public const string ThisMonth = "ThisMonth";
        public const string ThisAndLater = "ThisAndLater";
        public const string AllMonths = "AllMonths";

        public static readonly string[] All = [ThisMonth, ThisAndLater, AllMonths];
    }

    // Keeps an installment's months (its LedgerTransaction rows) in step with it. Every installment figure comes from here.
    public static class InstallmentSchedule
    {
        public const string PastMonthsMessage = "Months that are already past cannot be removed. Keep at least {0} month(s), or delete the whole installment.";

        // A total over N months: the total / N rounded to centavos, the last month taking the rounding so the months
        // always add up to the total exactly (₱100 over 6 = 5 x 16.67 + 16.65).
        public static List<decimal> Split(decimal total, int months)
        {
            if (months <= 0) return [];
            var each = Math.Round(total / months, 2, MidpointRounding.AwayFromZero);
            var amounts = Enumerable.Repeat(each, months).ToList();
            amounts[^1] = total - each * (months - 1);
            return amounts;
        }

        // Month k is due k - 1 months after the first, always counted from the first so dates never drift; a 31st
        // falls on the last day of shorter months.
        public static DateOnly DueDate(DateOnly firstDueDate, int number) => firstDueDate.AddMonths(number - 1);

        // Months already due on or before today: kept as history.
        public static bool IsPast(Domain.Entities.LedgerTransaction month, DateOnly today) => month.TransactionDate <= today;

        // Brings the months in line with the installment: every month gets its name, type, category, payment method and
        // due date; missing months up to TermMonths are added at MonthlyAmount; months past TermMonths are returned for
        // the caller to remove. Throws, changing nothing, when a month to remove is already past.
        public static List<Domain.Entities.LedgerTransaction> Apply(
            Domain.Entities.LedgerInstallment installment, DateOnly today, string actor, DateTime now)
        {
            var excess = installment.Transactions.Where(x => x.InstallmentNumber > installment.TermMonths).ToList();
            var pastExcess = excess.Where(x => IsPast(x, today)).ToList();
            if (pastExcess.Count > 0)
                throw new ConflictException(string.Format(PastMonthsMessage, pastExcess.Max(x => x.InstallmentNumber)));

            foreach (var month in excess) installment.Transactions.Remove(month);

            for (var number = 1; number <= installment.TermMonths; number++)
            {
                var month = installment.Transactions.FirstOrDefault(x => x.InstallmentNumber == number);
                if (month == null)
                {
                    month = new Domain.Entities.LedgerTransaction
                    {
                        LedgerInstallmentId = installment.LedgerInstallmentId,
                        InstallmentNumber = number,
                        Amount = installment.MonthlyAmount,
                        // Owned by the installment's owner.
                        CreatedBy = installment.CreatedBy,
                        DateCreated = now
                    };
                    installment.Transactions.Add(month);
                }

                month.TransactionType = installment.TransactionType;
                month.TransactionDate = DueDate(installment.FirstDueDate, number);
                month.Description = installment.Name;
                month.TransactionCategoryId = installment.TransactionCategoryId;
                month.TransactionCategory = installment.TransactionCategory;
                month.PaymentMethodId = installment.PaymentMethodId;
                month.PaymentMethod = installment.PaymentMethod;
                month.UpdatedBy = actor;
                month.DateUpdated = now;
            }

            return excess;
        }

        // Sets the amount of one month, of it and every later month, or of all months. The usual monthly amount (used for
        // months added later) follows unless only one month changes. Returns the months changed.
        public static List<Domain.Entities.LedgerTransaction> ChangeAmount(
            Domain.Entities.LedgerInstallment installment, int number, decimal amount, string scope, string actor, DateTime now)
        {
            var months = scope switch
            {
                InstallmentAmountScopes.ThisMonth => installment.Transactions.Where(x => x.InstallmentNumber == number),
                InstallmentAmountScopes.ThisAndLater => installment.Transactions.Where(x => x.InstallmentNumber >= number),
                _ => installment.Transactions
            };
            var changed = months.ToList();

            foreach (var month in changed)
            {
                month.Amount = amount;
                month.UpdatedBy = actor;
                month.DateUpdated = now;
            }

            if (scope != InstallmentAmountScopes.ThisMonth) installment.MonthlyAmount = amount;
            return changed;
        }
    }
}
