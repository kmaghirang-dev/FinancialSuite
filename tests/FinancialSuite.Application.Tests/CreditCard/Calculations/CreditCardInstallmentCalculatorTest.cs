using System;
using System.Linq;
using FluentAssertions;
using JetBrains.Annotations;
using FinancialSuite.Application.CreditCard.Calculations;
using Xunit;

namespace FinancialSuite.Application.Tests.CreditCard.Calculations;

[TestSubject(typeof(CreditCardInstallmentCalculator))]
public class CreditCardInstallmentCalculatorTest
{
    private static readonly DateOnly InitialBalanceDate = new(2026, 9, 30);

    private static LedgerInstallmentPlan Plan(decimal amount, int term, decimal amortization, decimal fee = 0m, DateOnly? first = null, DateOnly? preTermination = null)
        => new(Guid.NewGuid(), new DateOnly(2026, 10, 12), amount, term, amortization, fee, first ?? new DateOnly(2026, 10, 20), preTermination);

    [Fact]
    public void Schedule_ZeroPercentPlan_SplitsThePrincipalEvenlyWithNoInterest()
    {
        // Act
        var schedule = CreditCardInstallmentCalculator.Schedule(Plan(100_000m, 10, 10_000m));

        // Assert
        schedule.Should().HaveCount(10);
        schedule.Should().OnlyContain(x => x.Principal == 10_000m && x.Interest == 0m && x.Fee == 0m);
        schedule.First().Date.Should().Be(new DateOnly(2026, 10, 20));
        schedule.Last().Date.Should().Be(new DateOnly(2027, 7, 20));
    }

    [Fact]
    public void Schedule_UnevenSplit_TheLastChargeTakesTheRoundingSoThePrincipalAddsUp()
    {
        // Act
        var schedule = CreditCardInstallmentCalculator.Schedule(Plan(100_000m, 3, 33_333.34m));

        // Assert
        schedule.Select(x => x.Principal).Should().Equal(33_333.33m, 33_333.33m, 33_333.34m);
        schedule.Sum(x => x.Principal).Should().Be(100_000m);
        schedule.Sum(x => x.Total).Should().Be(3 * 33_333.34m);
    }

    [Fact]
    public void Schedule_WithInterestAndFee_SplitsEachChargeIntoPrincipalAndInterest_FeeOnTheFirst()
    {
        // Act: 12,000 over 12 months at 1,100 a month (1,200 interest), 500 processing fee.
        var schedule = CreditCardInstallmentCalculator.Schedule(Plan(12_000m, 12, 1_100m, 500m));

        // Assert
        schedule.Should().OnlyContain(x => x.Principal == 1_000m && x.Interest == 100m);
        schedule.First().Fee.Should().Be(500m);
        schedule.Skip(1).Should().OnlyContain(x => x.Fee == 0m);
    }

    [Fact]
    public void Schedule_PreTerminated_BillsTheRemainingPrincipalOnThePreTerminationDate()
    {
        // Act
        var schedule = CreditCardInstallmentCalculator.Schedule(Plan(100_000m, 10, 10_000m, preTermination: new DateOnly(2026, 11, 5)));

        // Assert
        schedule.Should().HaveCount(2);
        schedule[0].Principal.Should().Be(10_000m);
        schedule[1].Should().Match<InstallmentCharge>(x => x.IsPreTermination && x.Date == new DateOnly(2026, 11, 5) && x.Principal == 90_000m && x.Interest == 0m);
    }

    [Fact]
    public void Position_MidPlan_ReportsWhatIsBilledAndWhatRemains()
    {
        // Act: two of ten charges billed by Dec 10.
        var position = CreditCardInstallmentCalculator.Position(Plan(12_000m, 12, 1_100m, 500m), new DateOnly(2026, 12, 10), InitialBalanceDate);

        // Assert
        position.Status.Should().Be(InstallmentPlanStatus.Active);
        position.IsPreExisting.Should().BeFalse();
        position.BilledCount.Should().Be(2);
        position.RemainingCount.Should().Be(10);
        position.PrincipalBilled.Should().Be(2_000m);
        position.UnbilledPrincipal.Should().Be(10_000m);
        position.RemainingInterest.Should().Be(1_000m);
        position.RemainingObligation.Should().Be(11_000m);
        position.TotalInterest.Should().Be(1_700m);
        position.NextBillingDate.Should().Be(new DateOnly(2026, 12, 20));
    }

    [Fact]
    public void Position_PreTerminated_HasNothingLeft()
    {
        // Act
        var position = CreditCardInstallmentCalculator.Position(Plan(100_000m, 10, 10_000m, preTermination: new DateOnly(2026, 11, 5)), new DateOnly(2026, 12, 10), InitialBalanceDate);

        // Assert
        position.Status.Should().Be(InstallmentPlanStatus.PreTerminated);
        position.UnbilledPrincipal.Should().Be(0m);
        position.RemainingObligation.Should().Be(0m);
    }

    [Fact]
    public void UnbilledPrincipal_BeforeTheConversion_IsZero()
    {
        // Act & Assert
        CreditCardInstallmentCalculator.UnbilledPrincipal(Plan(100_000m, 10, 10_000m), new DateOnly(2026, 10, 1)).Should().Be(0m);
        CreditCardInstallmentCalculator.UnbilledPrincipal(Plan(100_000m, 10, 10_000m), new DateOnly(2026, 10, 15)).Should().Be(100_000m);
        CreditCardInstallmentCalculator.UnbilledPrincipal(Plan(100_000m, 10, 10_000m), new DateOnly(2026, 10, 20)).Should().Be(90_000m);
    }
}
