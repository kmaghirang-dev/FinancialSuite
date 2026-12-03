using Microsoft.EntityFrameworkCore;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Infrastructure.Persistence;

namespace FinancialSuite.Infrastructure.Seeders.DropDownDetailsSeeder
{
    // Runs on every start. It only adds what is missing and never renames, moves, reactivates or deletes anything, so
    // it is safe to run any number of times and never undoes changes made in the app.
    internal class DropDownDetailsSeeder(MyApplicationDbContext dbContext) : IDropDownDetailsSeeder
    {
        private const string Creator = "Seeder";

        public async Task Seed()
        {
            if (!await dbContext.Database.CanConnectAsync()) return;

            // Several hosts can start at once (the API tests start one per test class); the lock makes them seed one
            // after another so a value is not added twice.
            await using var transaction = await dbContext.Database.BeginTransactionAsync();
            await dbContext.Database.ExecuteSqlRawAsync(
                "EXEC sp_getapplock @Resource = 'DropDownDetailsSeeder', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 60000");

            // Loading every list with its values also links tree nodes to their parents and children.
            var lists = await dbContext.DropDownCategories
                .Include(x => x.DropDownDetails)
                .ToListAsync();

            AddFlatList(lists, DropDownCategoryValues.LoanType, LoanTypes);
            AddFlatList(lists, DropDownCategoryValues.PaymentMethod, PaymentMethods);
            AddLedgerCategories(lists);

            if (dbContext.ChangeTracker.HasChanges())
                await dbContext.SaveChangesAsync();

            await transaction.CommitAsync();
        }

        // ---------- Flat lists (matched by display value, as before) ----------

        private sealed record FlatValue(string Code, string DisplayValue, bool SupportsAutoDeduction = false, bool ForMoneyIn = true, bool ForMoneyOut = true);

        // SupportsAutoDeduction: advance from overpayments covers months automatically on their due date (auto-debit and salary deduction).
        private static readonly FlatValue[] LoanTypes =
        [
            new("AUTO_DEBIT", "Auto-Debit Loan", SupportsAutoDeduction: true),
            new("SALARY", "Salary Loan", SupportsAutoDeduction: true),
            new("PERSONAL", "Personal Loan"),
            new("INSTALLMENT", "Installment / Credit"),
            new("HOUSING", "Housing Loan"),
            new("OTHER", "Other"),
        ];

        // Cards are only used to pay; every other method can also receive money.
        private static readonly FlatValue[] PaymentMethods =
        [
            new("CASH", "Cash"),
            new("CREDIT_CARD", "Credit Card", ForMoneyIn: false),
            new("DEBIT_CARD", "Debit Card", ForMoneyIn: false),
            new("GCASH", "GCash"),
            new("MAYA", "Maya"),
            new("BANK_TRANSFER", "Bank Transfer"),
            new("OTHER", "Other"),
        ];

        private void AddFlatList(List<DropDownCategory> lists, string value, IEnumerable<FlatValue> values)
        {
            var list = GetOrAddList(lists, value, null);

            foreach (var item in values)
            {
                // The same description may exist in other lists, but only once within this one.
                if (list.DropDownDetails!.Any(x => string.Equals(x.DisplayValue, item.DisplayValue, StringComparison.OrdinalIgnoreCase))) continue;

                var detail = NewValue(list, null, item.Code, item.DisplayValue);
                detail.SupportsAutoDeduction = item.SupportsAutoDeduction;
                detail.ForMoneyIn = item.ForMoneyIn;
                detail.ForMoneyOut = item.ForMoneyOut;
            }
        }

        // ---------- Ledger category tree ----------

        // Name and code of a category with its subcategories, to any depth. Codes must stay stable: the seeder and the
        // Loan Tracker find categories by parent + code, and the category tree migration derived the codes of the
        // pre-tree categories from their names (upper case, " & " / spaces / "-" / "/" -> "_").
        private sealed record Node(string Code, string Name, params Node[] Children);

        private static Node Leaf(string code, string name) => new(code, name);

        private static readonly Node[] MoneyOutCategories =
        [
            new("BILLS", "Bills", Leaf("ELECTRICITY", "Electricity"), Leaf("WATER", "Water"), Leaf("INTERNET", "Internet"), Leaf("MOBILE", "Mobile / Load"), Leaf("OTHER", "Other")),
            new("HOUSING", "Housing", Leaf("HOUSE_RENT", "House Rent")),
            new("FAMILY", "Family", Leaf("ALLOWANCE", "Allowance"), Leaf("SUPPORT", "Support"), Leaf("OTHER", "Other")),
            new("CHURCH", "Church", Leaf("OTHER", "Other")),
            new("FOOD_DINING", "Food & Dining",
                Leaf("RESTAURANT", "Restaurant"), Leaf("FAST_FOOD", "Fast Food"), Leaf("CAFE", "Cafe"), Leaf("FOOD_DELIVERY", "Food Delivery"),
                Leaf("CONVENIENCE_STORE", "Convenience Store"), Leaf("OTHER", "Other")),
            new("GROCERIES", "Groceries", Leaf("SUPERMARKET", "Supermarket"), Leaf("WET_MARKET", "Wet Market"), Leaf("OTHER", "Other")),
            new("TRANSPORTATION", "Transportation",
                Leaf("FUEL", "Fuel"), Leaf("PARKING_TOLL", "Parking & Toll"), Leaf("PUBLIC_TRANSPORT", "Public Transport"),
                Leaf("RIDE_HAILING", "Ride-Hailing"), Leaf("OTHER", "Other")),
            new("GAMES_ENTERTAINMENT", "Games & Entertainment",
                Leaf("GAME_PURCHASE", "Game Purchase"), Leaf("IN_GAME_PURCHASE", "In-Game Purchase"), Leaf("MOVIES_EVENTS", "Movies & Events"), Leaf("OTHER", "Other")),
            new("SHOPPING", "Shopping",
                Leaf("CLOTHING", "Clothing"), Leaf("SHOES", "Shoes"), Leaf("BAGS", "Bags"), Leaf("GADGETS", "Gadgets"), Leaf("ONLINE_SHOPPING", "Online Shopping"),
                Leaf("HARDWARE_HOME", "Hardware / Home"), Leaf("GENERAL_MERCHANDISE", "General Merchandise"), Leaf("APPS", "Apps"), Leaf("OTHER", "Other")),
            new("HEALTHCARE", "Healthcare",
                Leaf("PHARMACY", "Pharmacy"), Leaf("PHARMACY_PERSONAL_CARE", "Pharmacy & Personal Care"), Leaf("CONSULTATION", "Consultation"), Leaf("OTHER", "Other")),
            new("LOANS_DEBT", "Loans & Debt", Leaf("INTEREST", "Interest"), Leaf("CARD_FEE", "Card Fee"), Leaf("LOAN_PAYMENT", "Loan Payment"), Leaf("OTHER", "Other")),
            new("SUBSCRIPTIONS", "Subscriptions",
                Leaf("STREAMING", "Streaming"), Leaf("GYM_MEMBERSHIP", "Gym Membership"), Leaf("SOFTWARE_AI", "Software / AI"),
                Leaf("SOFTWARE_DEV_TOOLS", "Software / Dev Tools"), Leaf("OTHER", "Other")),
            new("OTHER", "Other", Leaf("OTHER", "Other")),
        ];

        private static readonly Node[] MoneyInCategories =
        [
            new("SALARY", "Salary", Leaf("MONTHLY_SALARY", "Monthly Salary"), Leaf("13TH_MONTH", "13th Month Pay")),
            new("BONUS", "Bonus", Leaf("PERFORMANCE_BONUS", "Performance Bonus"), Leaf("CHRISTMAS_BONUS", "Christmas Bonus"), Leaf("OTHER", "Other")),
            new("FREELANCE", "Freelance", Leaf("PROJECT", "Project"), Leaf("OTHER", "Other")),
            new("BUSINESS", "Business", Leaf("SALES", "Sales"), Leaf("OTHER", "Other")),
            new("REFUND", "Refund", Leaf("PURCHASE_REFUND", "Purchase Refund"), Leaf("OTHER", "Other")),
            new("OTHER", "Other", Leaf("OTHER", "Other")),
        ];

        private void AddLedgerCategories(List<DropDownCategory> lists)
        {
            var types = GetOrAddList(lists, DropDownCategoryValues.TransactionType, null);
            var categories = GetOrAddList(lists, DropDownCategoryValues.TransactionCategory, types);

            var moneyIn = GetOrAddNode(types, null, TransactionTypeCodes.MoneyIn, "Money In");
            var moneyOut = GetOrAddNode(types, null, TransactionTypeCodes.MoneyOut, "Money Out");

            AddNodes(categories, moneyOut, MoneyOutCategories);
            AddNodes(categories, moneyIn, MoneyInCategories);
        }

        private void AddNodes(DropDownCategory list, DropDownDetail parent, IEnumerable<Node> nodes)
        {
            foreach (var node in nodes)
            {
                var detail = GetOrAddNode(list, parent, node.Code, node.Name);
                AddNodes(list, detail, node.Children);
            }
        }

        // Matched by parent + code (case-insensitive), so a renamed category is still found and not added again.
        private DropDownDetail GetOrAddNode(DropDownCategory list, DropDownDetail? parent, string code, string name)
        {
            var existing = list.DropDownDetails!.FirstOrDefault(x =>
                string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase) &&
                (parent == null
                    ? x.ParentDropDownDetailId == null && x.ParentDropDownDetail == null
                    : x.ParentDropDownDetail == parent || x.ParentDropDownDetailId == parent.DropDownDetailId));

            return existing ?? NewValue(list, parent, code, name);
        }

        // ---------- Shared ----------

        private DropDownCategory GetOrAddList(List<DropDownCategory> lists, string value, DropDownCategory? parent)
        {
            var existing = lists.FirstOrDefault(x => string.Equals(x.Value, value, StringComparison.OrdinalIgnoreCase));

            if (existing == null)
            {
                var now = DateTime.Now;
                existing = new DropDownCategory
                {
                    Value = value,
                    ParentDropDownCategory = parent,
                    CreatedBy = Creator,
                    DateCreated = now,
                    UpdatedBy = "",
                    DateUpdated = now,
                    IsActive = true,
                    DropDownDetails = new List<DropDownDetail>()
                };
                dbContext.DropDownCategories.Add(existing);
                lists.Add(existing);
            }

            existing.DropDownDetails ??= new List<DropDownDetail>();
            return existing;
        }

        private DropDownDetail NewValue(DropDownCategory list, DropDownDetail? parent, string code, string displayValue)
        {
            var now = DateTime.Now;
            var detail = new DropDownDetail
            {
                Code = code,
                DisplayValue = displayValue,
                DropDownCategory = list,
                ParentDropDownDetail = parent,
                CreatedBy = Creator,
                DateCreated = now,
                UpdatedBy = "",
                DateUpdated = now,
                IsActive = true
            };
            list.DropDownDetails!.Add(detail);
            dbContext.DropDownDetails.Add(detail);
            return detail;
        }
    }
}
