using System;
using System.Linq;
using FluentAssertions;
using JetBrains.Annotations;
using FinancialSuite.Application.ScheduledPayment.Calculations;
using FinancialSuite.Domain.Constants;
using Xunit;

namespace FinancialSuite.Application.Tests.ScheduledPayment.Calculations;

[TestSubject(typeof(ScheduledPaymentSchedule))]
public class ScheduledPaymentScheduleTest
{
    private static Domain.Entities.ScheduledPayment Recurring(DateOnly next, decimal amount = 449m, string unit = FrequencyUnits.Month, int interval = 1, string type = LedgerTransactionTypes.Expense)
    {
        var schedule = new Domain.Entities.ScheduledPayment
        {
            ScheduledPaymentId = Guid.NewGuid(),
            TransactionType = type,
            Name = "Netflix",
            Amount = amount,
            CategoryId = Guid.NewGuid(),
            CategoryDetailId = Guid.NewGuid(),
            PaymentMethodId = Guid.NewGuid(),
            FrequencyUnit = unit,
            FrequencyInterval = interval,
            IsEnabled = true,
            IsActive = true,
            CreatedBy = "owner@example.com"
        };
        ScheduledPaymentSchedule.SetNextTransactionDate(schedule, next);
        return schedule;
    }

    [Fact]
    public void Generate_MissedMonths_CatchesUpOnTheirOwnDates()
    {
        // Arrange: the API was down from Nov 3 to Nov 10; Nov 5 is due.
        var schedule = Recurring(new DateOnly(2026, 9, 5));

        // Act
        var created = ScheduledPaymentSchedule.Generate(schedule, new DateOnly(2026, 11, 10), "job");

        // Assert
        created.Select(x => x.TransactionDate).Should().Equal(new DateOnly(2026, 9, 5), new DateOnly(2026, 10, 5), new DateOnly(2026, 11, 5));
        created.Should().OnlyContain(x => x.ScheduledPeriodDate == x.TransactionDate && x.Amount == 449m && x.CreatedBy == "owner@example.com");
        created.Should().OnlyContain(x => x.CategoryId == schedule.CategoryId && x.CategoryDetailId == schedule.CategoryDetailId);
        schedule.NextGenerationDate.Should().Be(new DateOnly(2026, 12, 5));
    }

    [Fact]
    public void Generate_MoneyIn_CreatesIncomeRows()
    {
        // Arrange
        var salary = Recurring(new DateOnly(2026, 11, 15), 45_000m, type: LedgerTransactionTypes.Income);

        // Act
        var created = ScheduledPaymentSchedule.Generate(salary, new DateOnly(2026, 11, 20), "job");

        // Assert
        created.Should().ContainSingle(x => x.TransactionType == LedgerTransactionTypes.Income && x.Amount == 45_000m);
    }

    [Fact]
    public void Generate_RunTwice_DoesNotDuplicate()
    {
        // Arrange
        var schedule = Recurring(new DateOnly(2026, 11, 5));
        var today = new DateOnly(2026, 11, 20);
        ScheduledPaymentSchedule.Generate(schedule, today, "job");

        // Act: even with the next date pushed back, the existing period is not generated again.
        schedule.NextGenerationDate = new DateOnly(2026, 11, 5);
        var second = ScheduledPaymentSchedule.Generate(schedule, today, "job");

        // Assert
        second.Should().BeEmpty();
        schedule.Transactions.Should().ContainSingle();
    }

    [Fact]
    public void Occurrence_MonthEnd_StaysAnchoredToTheNextTransactionDate()
    {
        // Arrange
        var schedule = Recurring(new DateOnly(2026, 1, 31));

        // Act
        var dates = Enumerable.Range(0, 3).Select(i => ScheduledPaymentSchedule.Occurrence(schedule, i)).ToList();

        // Assert
        dates.Should().Equal(new DateOnly(2026, 1, 31), new DateOnly(2026, 2, 28), new DateOnly(2026, 3, 31));
    }

    [Theory]
    [InlineData(FrequencyUnits.Week, 2, 2026, 1, 15)]
    [InlineData(FrequencyUnits.Month, 3, 2026, 4, 1)]
    [InlineData(FrequencyUnits.Year, 1, 2027, 1, 1)]
    [InlineData(FrequencyUnits.Day, 10, 2026, 1, 11)]
    public void NextAfter_SupportsEveryFrequency(string unit, int interval, int year, int month, int day)
    {
        // Arrange
        var schedule = Recurring(new DateOnly(2026, 1, 1), unit: unit, interval: interval);

        // Act
        var next = ScheduledPaymentSchedule.NextAfter(schedule, new DateOnly(2026, 1, 1));

        // Assert
        next.Should().Be(new DateOnly(year, month, day));
    }

    [Fact]
    public void Generate_Disabled_CreatesNothingAndKeepsHistory()
    {
        // Arrange: November is generated, then Netflix is turned off.
        var schedule = Recurring(new DateOnly(2026, 11, 5));
        ScheduledPaymentSchedule.Generate(schedule, new DateOnly(2026, 11, 28), "job");
        schedule.IsEnabled = false;

        // Act
        var created = ScheduledPaymentSchedule.Generate(schedule, new DateOnly(2027, 1, 10), "job");

        // Assert
        created.Should().BeEmpty();
        schedule.Transactions.Should().ContainSingle(x => x.TransactionDate == new DateOnly(2026, 11, 5));
    }

    [Fact]
    public void ResumeFrom_TurnedBackOn_SkipsThePeriodsWhileOff()
    {
        // Arrange: off from late November, back on Feb 10.
        var schedule = Recurring(new DateOnly(2026, 11, 5));
        ScheduledPaymentSchedule.Generate(schedule, new DateOnly(2026, 11, 28), "job");
        var today = new DateOnly(2027, 2, 10);

        // Act
        ScheduledPaymentSchedule.ResumeFrom(schedule, today);
        var created = ScheduledPaymentSchedule.Generate(schedule, today, "job");

        // Assert
        created.Should().BeEmpty();
        schedule.NextGenerationDate.Should().Be(new DateOnly(2027, 3, 5));
    }

    [Fact]
    public void SetNextTransactionDate_AmountChanged_OnlyFutureRowsUseTheNewAmount()
    {
        // Arrange: Internet at 1,500 generated for Nov 10, then raised to 1,699 on Nov 25 (next date stays Dec 10).
        var schedule = Recurring(new DateOnly(2026, 11, 10), 1_500m);
        ScheduledPaymentSchedule.Generate(schedule, new DateOnly(2026, 11, 25), "job");
        schedule.Amount = 1_699m;

        // Act
        ScheduledPaymentSchedule.SetNextTransactionDate(schedule, schedule.NextGenerationDate!.Value);
        ScheduledPaymentSchedule.Generate(schedule, new DateOnly(2026, 12, 15), "job");

        // Assert
        schedule.Transactions.Select(x => (x.TransactionDate, x.Amount)).Should().Equal(
            (new DateOnly(2026, 11, 10), 1_500m),
            (new DateOnly(2026, 12, 10), 1_699m));
    }

    [Fact]
    public void Generate_EndDatePassed_StopsAndEnds()
    {
        // Arrange
        var schedule = Recurring(new DateOnly(2026, 1, 5));
        schedule.EndDate = new DateOnly(2026, 3, 31);

        // Act
        var created = ScheduledPaymentSchedule.Generate(schedule, new DateOnly(2026, 6, 1), "job");

        // Assert
        created.Should().HaveCount(3);
        schedule.NextGenerationDate.Should().BeNull();
    }

    [Fact]
    public void Generate_LastBillingOnTheEndDate_EndsRightAway()
    {
        // Arrange: an installment-like charge whose last billing is Apr 19.
        var schedule = Recurring(new DateOnly(2027, 4, 19), 1_508.17m);
        schedule.EndDate = new DateOnly(2027, 4, 19);

        // Act
        var created = ScheduledPaymentSchedule.Generate(schedule, new DateOnly(2027, 4, 20), "job");

        // Assert
        created.Should().ContainSingle();
        schedule.NextGenerationDate.Should().BeNull();
    }

    [Fact]
    public void MonthlyEquivalent_ConvertsEachFrequency()
    {
        ScheduledPaymentSchedule.MonthlyEquivalent(Recurring(new DateOnly(2026, 1, 1), 1_200m, FrequencyUnits.Year)).Should().Be(100m);
        ScheduledPaymentSchedule.MonthlyEquivalent(Recurring(new DateOnly(2026, 1, 1), 300m, FrequencyUnits.Month, 3)).Should().Be(100m);
        ScheduledPaymentSchedule.MonthlyEquivalent(Recurring(new DateOnly(2026, 1, 1), 120m, FrequencyUnits.Week)).Should().Be(520m);
    }

    [Fact]
    public void Upcoming_ListsBillingDatesInTheWindowOnly()
    {
        // Arrange
        var schedule = Recurring(new DateOnly(2026, 11, 14), 625.19m);
        ScheduledPaymentSchedule.Generate(schedule, new DateOnly(2026, 11, 26), "job");

        // Act
        var upcoming = ScheduledPaymentSchedule.Upcoming(schedule, new DateOnly(2026, 11, 26), new DateOnly(2027, 1, 31));

        // Assert
        upcoming.Should().Equal(new DateOnly(2026, 12, 14), new DateOnly(2027, 1, 14));
    }
}
