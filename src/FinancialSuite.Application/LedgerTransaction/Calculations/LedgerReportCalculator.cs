using FinancialSuite.Application.LedgerTransaction.Dtos;
using FinancialSuite.Domain.Constants;

namespace FinancialSuite.Application.LedgerTransaction.Calculations
{
    public static class LedgerReportCalculator
    {
        // rows must cover the selected period and the one before it (the handler loads the previous and selected year).
        public static LedgerReportDto Build(IEnumerable<Domain.Entities.LedgerTransaction> rows, int year, int? month)
        {
            var all = rows.ToList();
            var (from, to) = Range(year, month);
            var (previousFrom, previousTo) = month == null
                ? Range(year - 1, null)
                : Range(from.AddMonths(-1).Year, from.AddMonths(-1).Month);

            var period = InRange(all, from, to);

            return new LedgerReportDto
            {
                Year = year,
                Month = month,
                Period = Totals(period),
                PreviousPeriod = Totals(InRange(all, previousFrom, previousTo)),
                Months = Enumerable.Range(1, 12).Select(m =>
                {
                    var (monthFrom, monthTo) = Range(year, m);
                    var totals = Totals(InRange(all, monthFrom, monthTo));
                    return new LedgerMonthDto
                    {
                        Month = m,
                        TotalIncome = totals.TotalIncome,
                        TotalExpenses = totals.TotalExpenses,
                        NetCashFlow = totals.NetCashFlow,
                        RecurringExpenses = totals.RecurringExpenses,
                        RecurringIncome = totals.RecurringIncome
                    };
                }).ToList(),
                ExpensesByCategory = ByCategory(period, LedgerTransactionTypes.Expense),
                ExpensesByDetail = ByDetail(period, LedgerTransactionTypes.Expense),
                ExpensesByPaymentMethod = ByPaymentMethod(period, LedgerTransactionTypes.Expense),
                IncomeByCategory = ByCategory(period, LedgerTransactionTypes.Income),
                IncomeByDetail = ByDetail(period, LedgerTransactionTypes.Income),
                IncomeByPaymentMethod = ByPaymentMethod(period, LedgerTransactionTypes.Income)
            };
        }

        public static (DateOnly From, DateOnly To) Range(int year, int? month)
            => month == null
                ? (new DateOnly(year, 1, 1), new DateOnly(year, 12, 31))
                : (new DateOnly(year, month.Value, 1), new DateOnly(year, month.Value, DateTime.DaysInMonth(year, month.Value)));

        public static LedgerTotalsDto Totals(IEnumerable<Domain.Entities.LedgerTransaction> rows)
        {
            var list = rows.ToList();
            var income = list.Where(x => x.TransactionType == LedgerTransactionTypes.Income).Sum(x => x.Amount);
            var expenses = list.Where(x => x.TransactionType == LedgerTransactionTypes.Expense).ToList();

            return new LedgerTotalsDto
            {
                TotalIncome = income,
                TotalExpenses = expenses.Sum(x => x.Amount),
                NetCashFlow = income - expenses.Sum(x => x.Amount),
                RecurringExpenses = expenses.Where(x => x.ScheduledPaymentId != null).Sum(x => x.Amount),
                RecurringIncome = list.Where(x => x.TransactionType == LedgerTransactionTypes.Income && x.ScheduledPaymentId != null).Sum(x => x.Amount)
            };
        }

        private static List<Domain.Entities.LedgerTransaction> InRange(IEnumerable<Domain.Entities.LedgerTransaction> rows, DateOnly from, DateOnly to)
            => rows.Where(x => x.TransactionDate >= from && x.TransactionDate <= to).ToList();

        // Rolls every row up to its top-level category (Bills), whatever depth was chosen.
        private static List<LedgerBreakdownDto> ByCategory(IEnumerable<Domain.Entities.LedgerTransaction> rows, string type)
            => Group(rows, type,
                x => LedgerCategoryTree.TopLevel(x.TransactionCategory)?.DropDownDetailId ?? x.TransactionCategoryId,
                x => LedgerCategoryTree.TopLevel(x.TransactionCategory)?.DisplayValue ?? string.Empty,
                _ => string.Empty);

        // One line per chosen category; named by its path below the top level ("Electricity", "Utilities › Electricity").
        private static List<LedgerBreakdownDto> ByDetail(IEnumerable<Domain.Entities.LedgerTransaction> rows, string type)
            => Group(rows, type,
                x => x.TransactionCategoryId,
                x => DetailName(x.TransactionCategory),
                x => LedgerCategoryTree.TopLevel(x.TransactionCategory)?.DisplayValue ?? string.Empty);

        private static string DetailName(Domain.Entities.DropDownDetail? node)
        {
            var below = LedgerCategoryTree.PathBelowTop(node);
            return below.Length == 0 ? LedgerCategories.NoSubcategory : below;
        }

        private static List<LedgerBreakdownDto> ByPaymentMethod(IEnumerable<Domain.Entities.LedgerTransaction> rows, string type)
            => Group(rows, type,
                x => x.PaymentMethodId,
                x => x.PaymentMethod?.DisplayValue ?? string.Empty,
                _ => string.Empty);

        private static List<LedgerBreakdownDto> Group(
            IEnumerable<Domain.Entities.LedgerTransaction> rows,
            string type,
            Func<Domain.Entities.LedgerTransaction, Guid> key,
            Func<Domain.Entities.LedgerTransaction, string> name,
            Func<Domain.Entities.LedgerTransaction, string> categoryName)
            => rows
                .Where(x => x.TransactionType == type)
                .GroupBy(key)
                .Select(group => new LedgerBreakdownDto
                {
                    Id = group.Key,
                    Name = name(group.First()),
                    CategoryName = categoryName(group.First()),
                    Amount = group.Sum(x => x.Amount),
                    Count = group.Count()
                })
                .OrderByDescending(x => x.Amount)
                .ThenBy(x => x.Name)
                .ToList();
    }
}
