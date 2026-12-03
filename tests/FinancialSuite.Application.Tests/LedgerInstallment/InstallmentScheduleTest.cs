using System;
using System.Linq;
using FluentAssertions;
using JetBrains.Annotations;
using FinancialSuite.Application.LedgerInstallment.Calculations;
using FinancialSuite.Application.LedgerInstallment.Commands;
using FinancialSuite.Application.LedgerInstallment.Dtos;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Exceptions;
using Xunit;

namespace FinancialSuite.Application.Tests.LedgerInstallment;

[TestSubject(typeof(InstallmentSchedule))]
public class InstallmentScheduleTest
{
    private static readonly DateOnly Today = new(2026, 12, 3);
    private static readonly DateTime Now = new(2026, 12, 3, 10, 0, 0);

    private static Domain.Entities.LedgerInstallment Installment(int months, decimal monthly, DateOnly firstDue) => new()
    {
        LedgerInstallmentId = Guid.NewGuid(),
        TransactionType = LedgerTransactionTypes.Expense,
        Name = "Titan 22 (shoes)",
        TransactionCategoryId = Guid.NewGuid(),
        PaymentMethodId = Guid.NewGuid(),
        FirstDueDate = firstDue,
        TermMonths = months,
        MonthlyAmount = monthly,
        CreatedBy = "user"
    };

    // Creates the months the way the create handler does.
    private static Domain.Entities.LedgerInstallment Created(int months, decimal monthly, DateOnly firstDue)
    {
        var installment = Installment(months, monthly, firstDue);
        InstallmentSchedule.Apply(installment, Today, "user", Now);
        return installment;
    }

    [Fact]
    public void Split_AddsUpToTheTotal_LastMonthTakesTheRounding()
    {
        var amounts = InstallmentSchedule.Split(100m, 6);

        amounts.Should().Equal(16.67m, 16.67m, 16.67m, 16.67m, 16.67m, 16.65m);
        amounts.Sum().Should().Be(100m);
    }

    [Fact]
    public void Split_EvenTotal_EqualMonths()
    {
        InstallmentSchedule.Split(60m, 6).Should().AllBeEquivalentTo(10m);
    }

    [Fact]
    public void DueDate_CountsFromTheFirstDate_ClampingShortMonths()
    {
        var first = new DateOnly(2026, 1, 31);

        InstallmentSchedule.DueDate(first, 1).Should().Be(first);
        InstallmentSchedule.DueDate(first, 2).Should().Be(new DateOnly(2026, 2, 28));
        // Back on the 31st: dates never drift.
        InstallmentSchedule.DueDate(first, 3).Should().Be(new DateOnly(2026, 3, 31));
    }

    [Fact]
    public void Apply_CreatesOneLinkedRowPerMonth()
    {
        var installment = Created(6, 1508.17m, new DateOnly(2026, 11, 20));

        installment.Transactions.Should().HaveCount(6);
        installment.Transactions.Select(x => x.InstallmentNumber).Should().Equal(1, 2, 3, 4, 5, 6);
        installment.Transactions.Should().OnlyContain(x =>
            x.LedgerInstallmentId == installment.LedgerInstallmentId &&
            x.Amount == 1508.17m &&
            x.Description == "Titan 22 (shoes)" &&
            x.TransactionCategoryId == installment.TransactionCategoryId &&
            x.PaymentMethodId == installment.PaymentMethodId &&
            x.CreatedBy == "user");
        installment.Transactions.Last().TransactionDate.Should().Be(new DateOnly(2027, 4, 20));
    }

    [Fact]
    public void Apply_Extend_AddsMonthsAtTheMonthlyAmount_KeepingEditedMonths()
    {
        var installment = Created(6, 10m, new DateOnly(2026, 11, 1));
        installment.Transactions[1].Amount = 15m;

        installment.TermMonths = 10;
        var removed = InstallmentSchedule.Apply(installment, Today, "user", Now);

        removed.Should().BeEmpty();
        installment.Transactions.Should().HaveCount(10);
        installment.Transactions[1].Amount.Should().Be(15m);
        installment.Transactions.Where(x => x.InstallmentNumber > 6).Should().OnlyContain(x => x.Amount == 10m);
    }

    [Fact]
    public void Apply_Shorten_RemovesFutureMonths()
    {
        var installment = Created(10, 10m, new DateOnly(2026, 11, 1));

        installment.TermMonths = 6;
        var removed = InstallmentSchedule.Apply(installment, Today, "user", Now);

        removed.Select(x => x.InstallmentNumber).Should().Equal(7, 8, 9, 10);
        installment.Transactions.Should().HaveCount(6);
    }

    [Fact]
    public void Apply_Shorten_RefusesToRemovePastMonths()
    {
        // Months 1 (Nov) and 2 (Dec 1) are past on Dec 3.
        var installment = Created(6, 10m, new DateOnly(2026, 11, 1));

        installment.TermMonths = 1;
        var act = () => InstallmentSchedule.Apply(installment, Today, "user", Now);

        act.Should().Throw<ConflictException>().WithMessage("*at least 2 month(s)*");
        installment.Transactions.Should().HaveCount(6);
    }

    [Fact]
    public void Apply_NewFirstDueDate_MovesEveryMonth()
    {
        var installment = Created(3, 10m, new DateOnly(2026, 11, 1));

        installment.FirstDueDate = new DateOnly(2026, 11, 15);
        InstallmentSchedule.Apply(installment, Today, "user", Now);

        installment.Transactions.Select(x => x.TransactionDate).Should().Equal(
            new DateOnly(2026, 11, 15), new DateOnly(2026, 12, 15), new DateOnly(2027, 1, 15));
    }

    [Theory]
    [InlineData(InstallmentAmountScopes.ThisMonth, new[] { 10, 10, 12, 10, 10, 10 }, 10)]
    [InlineData(InstallmentAmountScopes.ThisAndLater, new[] { 10, 10, 12, 12, 12, 12 }, 12)]
    [InlineData(InstallmentAmountScopes.AllMonths, new[] { 12, 12, 12, 12, 12, 12 }, 12)]
    public void ChangeAmount_ChangesTheChosenMonths(string scope, int[] expected, int expectedMonthly)
    {
        var installment = Created(6, 10m, new DateOnly(2026, 11, 1));

        InstallmentSchedule.ChangeAmount(installment, 3, 12m, scope, "user", Now);

        installment.Transactions.Select(x => x.Amount).Should().Equal(expected.Select(x => (decimal)x));
        installment.MonthlyAmount.Should().Be(expectedMonthly);
    }

    [Fact]
    public void Summary_SplitsPastAndRemaining()
    {
        var installment = Created(6, 10m, new DateOnly(2026, 11, 1));
        var dto = new LedgerInstallmentDto();

        LedgerInstallmentProfile.Summarize(dto, installment.Transactions, Today);

        dto.TotalAmount.Should().Be(60m);
        dto.PastCount.Should().Be(2);
        dto.PastAmount.Should().Be(20m);
        dto.RemainingAmount.Should().Be(40m);
        dto.NextDueDate.Should().Be(new DateOnly(2027, 1, 1));
        dto.Status.Should().Be("Active");
    }

    [Theory]
    [InlineData(100.0, null, true)]
    [InlineData(null, 10.0, true)]
    [InlineData(100.0, 10.0, false)]
    [InlineData(null, null, false)]
    [InlineData(0.05, null, false)]
    public void CreateValidator_NeedsExactlyOneAmount(double? total, double? monthly, bool valid)
    {
        var command = new CreateLedgerInstallmentCommand
        {
            TransactionType = LedgerTransactionTypes.Expense,
            Name = "Titan",
            TransactionCategoryId = Guid.NewGuid(),
            PaymentMethodId = Guid.NewGuid(),
            FirstDueDate = new DateOnly(2026, 11, 1),
            TermMonths = 6,
            TotalAmount = (decimal?)total,
            MonthlyAmount = (decimal?)monthly
        };

        new CreateLedgerInstallmentCommandValidator().Validate(command).IsValid.Should().Be(valid);
    }
}
