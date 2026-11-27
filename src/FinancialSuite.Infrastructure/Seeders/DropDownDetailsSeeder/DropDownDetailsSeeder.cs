using Microsoft.EntityFrameworkCore;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinancialSuite.Infrastructure.Seeders.DropDownDetailsSeeder
{
    internal class DropDownDetailsSeeder(MyApplicationDbContext dbContext) : IDropDownDetailsSeeder
    {
        public async Task Seed()
        {
            try
            {
                if (await dbContext.Database.CanConnectAsync())
                {
                    // Several hosts can start at once (the API tests start one per test class); the lock makes them
                    // seed one after another so a new category is not added twice.
                    await using var transaction = await dbContext.Database.BeginTransactionAsync();
                    await dbContext.Database.ExecuteSqlRawAsync(
                        "EXEC sp_getapplock @Resource = 'DropDownDetailsSeeder', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 60000");

                    var list = await dbContext.DropDownCategories
                        .Include(x => x.DropDownDetails)
                        .ToListAsync();

                    var mediaType = GetDataMediaType();
                    var status = GetDataMediaStatus();

                    AddDetails(list, mediaType);
                    AddDetails(list, status);
                    AddDetails(list, GetDataLoanType());
                    AddDetails(list, GetDataLedger());

                    if (dbContext.ChangeTracker.HasChanges())
                        await dbContext.SaveChangesAsync();

                    await transaction.CommitAsync();
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        private void AddDetails(List<DropDownCategory> list, IEnumerable<DropDownDetail> details)
        {
            foreach (var detail in details)
            {
                var category = GetOrAddCategory(list, detail.DropDownCategory!);

                // The same description may exist in other categories, but only once within this one.
                if (category.DropDownDetails!.Any(x => string.Equals(x.DisplayValue, detail.DisplayValue, StringComparison.OrdinalIgnoreCase))) continue;

                detail.DropDownCategoryId = category.DropDownCategoryId;
                detail.DropDownCategory = category;
                category.DropDownDetails!.Add(detail);
                dbContext.DropDownDetails.Add(detail);
            }
        }

        private DropDownCategory GetOrAddCategory(List<DropDownCategory> list, DropDownCategory category)
        {
            var existing = list.FirstOrDefault(x => string.Equals(x.Value, category.Value, StringComparison.OrdinalIgnoreCase));

            if (existing == null)
            {
                existing = category;
                dbContext.DropDownCategories.Add(existing);
                list.Add(existing);
            }

            existing.DropDownDetails ??= new List<DropDownDetail>();
            return existing;
        }

        private IEnumerable<DropDownDetail> GetDataMediaType()
        {
            var dateTime = DateTime.Now;
            var creator = "Seeder";

            var mediaType = new DropDownCategory
            {
                Value = DropDownCategoryValues.MediaType,
                CreatedBy = creator,
                DateCreated = dateTime,
                UpdatedBy = "",
                DateUpdated = dateTime,
                IsActive = true
            };

            return new List<DropDownDetail>
            {
                new DropDownDetail
                {
                    Code = "ANIME_SERIES",
                    DisplayValue = "Anime Series",
                    CreatedBy = creator,
                    DateCreated = dateTime,
                    UpdatedBy = "",
                    DateUpdated = dateTime,
                    IsActive = true,
                    DropDownCategory = mediaType
                },
                new DropDownDetail
                {
                    Code = "ANIME_MOVIE",
                    DisplayValue = "Anime Movie",
                    CreatedBy = creator,
                    DateCreated = dateTime,
                    UpdatedBy = "",
                    DateUpdated = dateTime,
                    IsActive = true,
                    DropDownCategory = mediaType
                },
                new DropDownDetail
                {
                    Code = "MOVIE",
                    DisplayValue = "Movie",
                    CreatedBy = creator,
                    DateCreated = dateTime,
                    UpdatedBy = "",
                    DateUpdated = dateTime,
                    IsActive = true,
                    DropDownCategory = mediaType
                },
                new DropDownDetail
                {
                    Code = "SERIES",
                    DisplayValue = "Series",
                    CreatedBy = creator,
                    DateCreated = dateTime,
                    UpdatedBy = "",
                    DateUpdated = dateTime,
                    IsActive = true,
                    DropDownCategory = mediaType
                },
                new DropDownDetail
                {
                    Code = "KDRAMA",
                    DisplayValue = "Kdrama",
                    CreatedBy = creator,
                    DateCreated = dateTime,
                    UpdatedBy = "",
                    DateUpdated = dateTime,
                    IsActive = true,
                    DropDownCategory = mediaType
                },
            };
        }

        private IEnumerable<DropDownDetail> GetDataMediaStatus()
        {

            var dateTime = DateTime.Now;
            var creator = "Seeder";

            var mediaStatus = new DropDownCategory
            {
                Value = "MediaStatus",
                CreatedBy = creator,
                DateCreated = dateTime,
                UpdatedBy = "",
                DateUpdated = dateTime,
                IsActive = true
            };

            return new List<DropDownDetail>
            {
                new DropDownDetail
                {
                    Code = "DONE",
                    DisplayValue = "Done",
                    CreatedBy = creator,
                    DateCreated = dateTime,
                    UpdatedBy = "",
                    DateUpdated = dateTime,
                    IsActive = true,
                    DropDownCategory = mediaStatus

                },
                new DropDownDetail
                {
                    Code = "PENDING",
                    DisplayValue = "Pending",
                    CreatedBy = creator,
                    DateCreated = dateTime,
                    UpdatedBy = "",
                    DateUpdated = dateTime,
                    IsActive = true,
                    DropDownCategory = mediaStatus

                },
                new DropDownDetail
                {
                    Code = "WAITING",
                    DisplayValue = "Waiting for next season.",
                    CreatedBy = creator,
                    DateCreated = dateTime,
                    UpdatedBy = "",
                    DateUpdated = dateTime,
                    IsActive = true,
                    DropDownCategory = mediaStatus
                },
                new DropDownDetail
                {
                    Code = "ONGOING",
                    DisplayValue = "On-going",
                    CreatedBy = creator,
                    DateCreated = dateTime,
                    UpdatedBy = "",
                    DateUpdated = dateTime,
                    IsActive = true,
                    DropDownCategory = mediaStatus
                },
            };
        }

        // SupportsAutoDeduction: advance from overpayments covers months automatically on their due date (auto-debit and salary deduction).
        private IEnumerable<DropDownDetail> GetDataLoanType()
        {
            var dateTime = DateTime.Now;
            var creator = "Seeder";

            var loanType = new DropDownCategory
            {
                Value = DropDownCategoryValues.LoanType,
                CreatedBy = creator,
                DateCreated = dateTime,
                UpdatedBy = "",
                DateUpdated = dateTime,
                IsActive = true
            };

            DropDownDetail Detail(string code, string displayValue, bool supportsAutoDeduction) => new DropDownDetail
            {
                Code = code,
                DisplayValue = displayValue,
                SupportsAutoDeduction = supportsAutoDeduction,
                CreatedBy = creator,
                DateCreated = dateTime,
                UpdatedBy = "",
                DateUpdated = dateTime,
                IsActive = true,
                DropDownCategory = loanType
            };

            return new List<DropDownDetail>
            {
                Detail("AUTO_DEBIT", "Auto-Debit Loan", true),
                Detail("SALARY", "Salary Loan", true),
                Detail("PERSONAL", "Personal Loan", false),
                Detail("INSTALLMENT", "Installment / Credit", false),
                Detail("HOUSING", "Housing Loan", false),
                Detail("OTHER", "Other", false),
            };
        }

        private static readonly string[] MoneyOutOnlyPaymentMethods = ["CREDIT_CARD", "DEBIT_CARD"];

        // Payment methods and the ledger's income/expense categories. Each category is its own DropDownCategory
        // ("Expense.Bills"); its details are the specific items the ledger records.
        private IEnumerable<DropDownDetail> GetDataLedger()
        {
            var dateTime = DateTime.Now;
            var creator = "Seeder";

            var categories = new (string Value, (string Code, string DisplayValue)[] Details)[]
            {
                (DropDownCategoryValues.PaymentMethod,
                [
                    ("CASH", "Cash"), ("CREDIT_CARD", "Credit Card"), ("DEBIT_CARD", "Debit Card"), ("GCASH", "GCash"),
                    ("MAYA", "Maya"), ("BANK_TRANSFER", "Bank Transfer"), ("OTHER", "Other")
                ]),
                (DropDownCategoryValues.ExpenseCategoryPrefix + "Bills",
                [
                    ("ELECTRICITY", "Electricity"), ("WATER", "Water"), ("INTERNET", "Internet"), ("MOBILE", "Mobile / Load"), ("OTHER", "Other")
                ]),
                (DropDownCategoryValues.ExpenseCategoryPrefix + "Family",
                [
                    ("ALLOWANCE", "Allowance"), ("SUPPORT", "Support"), ("OTHER", "Other")
                ]),
                (DropDownCategoryValues.ExpenseCategoryPrefix + "Food & Dining",
                [
                    ("RESTAURANT", "Restaurant"), ("FAST_FOOD", "Fast Food"), ("CAFE", "Cafe"), ("FOOD_DELIVERY", "Food Delivery"),
                    ("CONVENIENCE_STORE", "Convenience Store"), ("OTHER", "Other")
                ]),
                (DropDownCategoryValues.ExpenseCategoryPrefix + "Groceries",
                [
                    ("SUPERMARKET", "Supermarket"), ("WET_MARKET", "Wet Market"), ("OTHER", "Other")
                ]),
                (DropDownCategoryValues.ExpenseCategoryPrefix + "Transportation",
                [
                    ("FUEL", "Fuel"), ("PARKING_TOLL", "Parking & Toll"), ("PUBLIC_TRANSPORT", "Public Transport"),
                    ("RIDE_HAILING", "Ride-Hailing"), ("OTHER", "Other")
                ]),
                (DropDownCategoryValues.ExpenseCategoryPrefix + "Games & Entertainment",
                [
                    ("GAME_PURCHASE", "Game Purchase"), ("IN_GAME_PURCHASE", "In-Game Purchase"), ("MOVIES_EVENTS", "Movies & Events"), ("OTHER", "Other")
                ]),
                (DropDownCategoryValues.ExpenseCategoryPrefix + "Shopping",
                [
                    ("CLOTHING", "Clothing"), ("SHOES", "Shoes"), ("BAGS", "Bags"), ("GADGETS", "Gadgets"), ("ONLINE_SHOPPING", "Online Shopping"),
                    ("HARDWARE_HOME", "Hardware / Home"), ("GENERAL_MERCHANDISE", "General Merchandise"), ("APPS", "Apps"), ("OTHER", "Other")
                ]),
                (DropDownCategoryValues.ExpenseCategoryPrefix + "Healthcare",
                [
                    ("PHARMACY", "Pharmacy"), ("PHARMACY_PERSONAL_CARE", "Pharmacy & Personal Care"), ("CONSULTATION", "Consultation"), ("OTHER", "Other")
                ]),
                (DropDownCategoryValues.ExpenseCategoryPrefix + "Loans & Debt",
                [
                    ("INTEREST", "Interest"), ("CARD_FEE", "Card Fee"), ("LOAN_PAYMENT", "Loan Payment"), ("OTHER", "Other")
                ]),
                (DropDownCategoryValues.ExpenseCategoryPrefix + "Subscriptions",
                [
                    ("STREAMING", "Streaming"), ("GYM_MEMBERSHIP", "Gym Membership"), ("SOFTWARE_AI", "Software / AI"),
                    ("SOFTWARE_DEV_TOOLS", "Software / Dev Tools"), ("OTHER", "Other")
                ]),
                (DropDownCategoryValues.ExpenseCategoryPrefix + "Other",
                [
                    ("OTHER", "Other")
                ]),
                (DropDownCategoryValues.IncomeCategoryPrefix + "Salary",
                [
                    ("MONTHLY_SALARY", "Monthly Salary"), ("13TH_MONTH", "13th Month Pay")
                ]),
                (DropDownCategoryValues.IncomeCategoryPrefix + "Bonus",
                [
                    ("PERFORMANCE_BONUS", "Performance Bonus"), ("CHRISTMAS_BONUS", "Christmas Bonus"), ("OTHER", "Other")
                ]),
                (DropDownCategoryValues.IncomeCategoryPrefix + "Freelance",
                [
                    ("PROJECT", "Project"), ("OTHER", "Other")
                ]),
                (DropDownCategoryValues.IncomeCategoryPrefix + "Business",
                [
                    ("SALES", "Sales"), ("OTHER", "Other")
                ]),
                (DropDownCategoryValues.IncomeCategoryPrefix + "Refund",
                [
                    ("PURCHASE_REFUND", "Purchase Refund"), ("OTHER", "Other")
                ]),
                (DropDownCategoryValues.IncomeCategoryPrefix + "Other",
                [
                    ("OTHER", "Other")
                ]),
            };

            return categories.SelectMany(category =>
            {
                var dropDownCategory = new DropDownCategory
                {
                    Value = category.Value,
                    CreatedBy = creator,
                    DateCreated = dateTime,
                    UpdatedBy = "",
                    DateUpdated = dateTime,
                    IsActive = true
                };

                return category.Details.Select(detail => new DropDownDetail
                {
                    Code = detail.Code,
                    DisplayValue = detail.DisplayValue,
                    // Cards are only used to pay; every other method can also receive money.
                    ForMoneyIn = category.Value != DropDownCategoryValues.PaymentMethod || !MoneyOutOnlyPaymentMethods.Contains(detail.Code),
                    ForMoneyOut = true,
                    CreatedBy = creator,
                    DateCreated = dateTime,
                    UpdatedBy = "",
                    DateUpdated = dateTime,
                    IsActive = true,
                    DropDownCategory = dropDownCategory
                });
            }).ToList();
        }
    }
}
