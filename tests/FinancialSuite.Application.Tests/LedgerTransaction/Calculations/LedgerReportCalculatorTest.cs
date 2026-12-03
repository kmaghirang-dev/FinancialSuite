using System;
using System.Collections.Generic;
using FluentAssertions;
using JetBrains.Annotations;
using FinancialSuite.Application.LedgerTransaction.Calculations;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Entities;
using Xunit;

namespace FinancialSuite.Application.Tests.LedgerTransaction.Calculations;

[TestSubject(typeof(LedgerReportCalculator))]
public class LedgerReportCalculatorTest
{
    private static DropDownDetail Node(string name, DropDownDetail? parent, string? code = null)
    {
        var node = new DropDownDetail { DropDownDetailId = Guid.NewGuid(), Code = code ?? name.ToUpperInvariant(), DisplayValue = name, IsActive = true, ParentDropDownDetail = parent, ParentDropDownDetailId = parent?.DropDownDetailId };
        parent?.ChildDropDownDetails.Add(node);
        return node;
    }

    private static readonly DropDownDetail MoneyOut = Node("Money Out", null, TransactionTypeCodes.MoneyOut);
    private static readonly DropDownDetail MoneyIn = Node("Money In", null, TransactionTypeCodes.MoneyIn);
    private static readonly DropDownDetail Groceries = Node("Groceries", MoneyOut);
    private static readonly DropDownDetail Subscriptions = Node("Subscriptions", MoneyOut);
    private static readonly DropDownDetail Salary = Node("Salary", MoneyIn);
    private static readonly DropDownDetail CreditCard = new() { DropDownDetailId = Guid.NewGuid(), DisplayValue = "Credit Card" };
    private static readonly DropDownDetail Bank = new() { DropDownDetailId = Guid.NewGuid(), DisplayValue = "Bank Transfer" };

    // subcategory: a child of the category with that name; null = the category itself (no subcategory).
    private static Domain.Entities.LedgerTransaction Row(string type, DateOnly date, decimal amount, DropDownDetail category, DropDownDetail method, bool recurring = false, string? subcategory = "Item")
    {
        var node = subcategory == null ? category : Node(subcategory, category);
        return new Domain.Entities.LedgerTransaction
        {
            TransactionType = type,
            TransactionDate = date,
            Amount = amount,
            TransactionCategoryId = node.DropDownDetailId,
            TransactionCategory = node,
            PaymentMethodId = method.DropDownDetailId,
            PaymentMethod = method,
            ScheduledPaymentId = recurring ? Guid.NewGuid() : null
        };
    }

    [Fact]
    public void Build_Month_NetsIncomeAgainstExpensesAndSplitsRecurring()
    {
        // Arrange
        var rows = new List<Domain.Entities.LedgerTransaction>
        {
            Row(LedgerTransactionTypes.Income, new DateOnly(2026, 11, 15), 45_000m, Salary, Bank, recurring: true),
            Row(LedgerTransactionTypes.Expense, new DateOnly(2026, 11, 8), 3_250m, Groceries, CreditCard),
            Row(LedgerTransactionTypes.Expense, new DateOnly(2026, 11, 5), 449m, Subscriptions, CreditCard, recurring: true),
            Row(LedgerTransactionTypes.Expense, new DateOnly(2026, 11, 20), 5_000m, Subscriptions, CreditCard, subcategory: null),
            Row(LedgerTransactionTypes.Expense, new DateOnly(2026, 10, 20), 1_000m, Groceries, CreditCard),
        };

        // Act
        var report = LedgerReportCalculator.Build(rows, 2026, 11);

        // Assert
        report.Period.TotalIncome.Should().Be(45_000m);
        report.Period.TotalExpenses.Should().Be(8_699m);
        report.Period.NetCashFlow.Should().Be(36_301m);
        report.Period.RecurringExpenses.Should().Be(449m);
        report.Period.RecurringIncome.Should().Be(45_000m);
        report.PreviousPeriod.TotalExpenses.Should().Be(1_000m);
        report.Months[10].TotalExpenses.Should().Be(8_699m);
        report.ExpensesByCategory.Should().HaveCount(2);
        report.ExpensesByCategory[0].Name.Should().Be("Subscriptions");
        report.ExpensesByCategory[0].Amount.Should().Be(5_449m);
        report.ExpensesByDetail.Should().Contain(x => x.Name == LedgerCategories.NoSubcategory && x.Amount == 5_000m);
        report.ExpensesByPaymentMethod.Should().ContainSingle(x => x.Name == "Credit Card" && x.Amount == 8_699m);
        report.IncomeByPaymentMethod.Should().ContainSingle(x => x.Name == "Bank Transfer" && x.Amount == 45_000m);
    }

    [Fact]
    public void Build_Year_ComparesWithThePreviousYear()
    {
        // Arrange
        var rows = new List<Domain.Entities.LedgerTransaction>
        {
            Row(LedgerTransactionTypes.Expense, new DateOnly(2026, 3, 1), 700m, Groceries, CreditCard),
            Row(LedgerTransactionTypes.Expense, new DateOnly(2025, 3, 1), 500m, Groceries, CreditCard),
        };

        // Act
        var report = LedgerReportCalculator.Build(rows, 2026, null);

        // Assert
        report.Period.TotalExpenses.Should().Be(700m);
        report.PreviousPeriod.TotalExpenses.Should().Be(500m);
        report.Months.Should().HaveCount(12);
    }

    [Fact]
    public void Build_DeeperCategories_RollUpToTheTopLevelCategory()
    {
        // Arrange: Bills › Utilities › Electricity (three levels) and Bills › Internet.
        var bills = Node("Bills", MoneyOut);
        var utilities = Node("Utilities", bills);
        var rows = new List<Domain.Entities.LedgerTransaction>
        {
            Row(LedgerTransactionTypes.Expense, new DateOnly(2026, 11, 3), 2_000m, utilities, CreditCard, subcategory: "Electricity"),
            Row(LedgerTransactionTypes.Expense, new DateOnly(2026, 11, 4), 1_500m, bills, CreditCard, subcategory: "Internet"),
        };

        // Act
        var report = LedgerReportCalculator.Build(rows, 2026, 11);

        // Assert
        report.ExpensesByCategory.Should().ContainSingle();
        report.ExpensesByCategory[0].Id.Should().Be(bills.DropDownDetailId);
        report.ExpensesByCategory[0].Name.Should().Be("Bills");
        report.ExpensesByCategory[0].Amount.Should().Be(3_500m);
        report.ExpensesByDetail.Should().Contain(x => x.Name == "Utilities › Electricity" && x.CategoryName == "Bills" && x.Amount == 2_000m);
        report.ExpensesByDetail.Should().Contain(x => x.Name == "Internet" && x.CategoryName == "Bills" && x.Amount == 1_500m);
    }
}
