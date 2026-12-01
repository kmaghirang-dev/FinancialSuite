using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using JetBrains.Annotations;
using FinancialSuite.Application.CreditCard.Calculations;
using Xunit;

namespace FinancialSuite.Application.Tests.CreditCard.Calculations;

[TestSubject(typeof(CreditCardDebtCalculator))]
public class CreditCardDebtCalculatorTest
{
    private static readonly DateOnly SeptemberCutoff = new(2026, 9, 30);
    private static readonly DateOnly OctoberCutoff = new(2026, 10, 31);
    private static readonly DateOnly NovemberCutoff = new(2026, 11, 30);
    private static readonly DateOnly DecemberCutoff = new(2026, 12, 31);

    private static LedgerStatement Statement(DateOnly cutoff, decimal closing, Guid? id = null)
        => new(id ?? Guid.NewGuid(), cutoff.AddDays(5), new DateOnly(cutoff.Year, cutoff.Month, 1), cutoff, closing);

    private static LedgerPayment Payment(DateOnly date, decimal amount, Guid? id = null)
        => new(id ?? Guid.NewGuid(), date, amount);

    [Fact]
    public void Calculate_WithOnlyTheInitialBalance_HasNoCompletedPeriodsAndAnOpenPeriodFromTheBaseline()
    {
        // Act
        var ledger = CreditCardDebtCalculator.Calculate(100_000m, SeptemberCutoff, [], []);

        // Assert
        ledger.Periods.Should().BeEmpty();
        ledger.OpenPeriod.SinceDate.Should().Be(SeptemberCutoff);
        ledger.OpenPeriod.LatestStatementId.Should().BeNull();
        ledger.OpenPeriod.OpeningBalance.Should().Be(100_000m);
        ledger.OpenPeriod.PaymentsSoFar.Should().Be(0m);
        ledger.CurrentOutstanding.Should().Be(100_000m);
        ledger.DebtReduction.Should().Be(0m);
        ledger.DebtReductionPercent.Should().Be(0m);
    }

    [Fact]
    public void Calculate_FirstStatement_OpensFromTheInitialBalance()
    {
        // Act
        var ledger = CreditCardDebtCalculator.Calculate(100_000m, SeptemberCutoff, [Statement(OctoberCutoff, 104_000m)], []);

        // Assert
        var period = ledger.Periods.Should().ContainSingle().Subject;
        period.OpensFromInitialBalance.Should().BeTrue();
        period.PreviousCutoffDate.Should().Be(SeptemberCutoff);
        period.OpeningBalance.Should().Be(100_000m);
    }

    [Fact]
    public void Calculate_StatementWithNoPayments_ActivityIsTheBalanceIncrease()
    {
        // Act
        var ledger = CreditCardDebtCalculator.Calculate(100_000m, SeptemberCutoff, [Statement(OctoberCutoff, 104_000m)], []);

        // Assert
        var period = ledger.Periods.Single();
        period.TotalPayments.Should().Be(0m);
        period.PaymentCount.Should().Be(0);
        period.EstimatedNetActivity.Should().Be(4_000m);
        period.NetDebtMovement.Should().Be(4_000m);
        period.DebtStatus.Should().Be(DebtStatus.Increased);
    }

    [Fact]
    public void Calculate_StatementWithOnePayment_DebtIncreasingDespitePayment_MatchesTheOctoberExample()
    {
        // Arrange: September closing 100,000; paid 10,000; October closing 105,000.
        var statements = new[] { Statement(OctoberCutoff, 105_000m) };
        var payments = new[] { Payment(new DateOnly(2026, 10, 15), 10_000m) };

        // Act
        var ledger = CreditCardDebtCalculator.Calculate(100_000m, SeptemberCutoff, statements, payments);

        // Assert
        var period = ledger.Periods.Single();
        period.OpeningBalance.Should().Be(100_000m);
        period.TotalPayments.Should().Be(10_000m);
        period.PaymentCount.Should().Be(1);
        period.EstimatedNetActivity.Should().Be(15_000m);
        period.ClosingBalance.Should().Be(105_000m);
        period.NetDebtMovement.Should().Be(5_000m);
        period.DebtStatus.Should().Be(DebtStatus.Increased);
    }

    [Fact]
    public void Calculate_StatementWithMultiplePayments_DebtDecreasingDespiteNewActivity_MatchesTheNovemberExample()
    {
        // Arrange: previous 105,000; paid 12,000 + 8,000; next 95,000.
        var statements = new[] { Statement(OctoberCutoff, 105_000m), Statement(NovemberCutoff, 95_000m) };
        var payments = new[]
        {
            Payment(new DateOnly(2026, 11, 3), 12_000m),
            Payment(new DateOnly(2026, 11, 20), 8_000m)
        };

        // Act
        var ledger = CreditCardDebtCalculator.Calculate(100_000m, SeptemberCutoff, statements, payments);

        // Assert
        var november = ledger.Periods[1];
        november.OpeningBalance.Should().Be(105_000m);
        november.TotalPayments.Should().Be(20_000m);
        november.PaymentCount.Should().Be(2);
        november.EstimatedNetActivity.Should().Be(10_000m);
        november.ClosingBalance.Should().Be(95_000m);
        november.NetDebtMovement.Should().Be(-10_000m);
        november.DebtStatus.Should().Be(DebtStatus.Decreased);
    }

    [Fact]
    public void Calculate_RefundsExceedingCharges_GivesNegativeEstimatedNetActivity()
    {
        // Arrange: 100,000 → 80,000 with only 10,000 paid, so 10,000 more came off through credits/refunds.
        var ledger = CreditCardDebtCalculator.Calculate(100_000m, SeptemberCutoff,
            [Statement(OctoberCutoff, 80_000m)],
            [Payment(new DateOnly(2026, 10, 10), 10_000m)]);

        // Assert
        var period = ledger.Periods.Single();
        period.EstimatedNetActivity.Should().Be(-10_000m);
        period.NetDebtMovement.Should().Be(-20_000m);
        period.DebtStatus.Should().Be(DebtStatus.Decreased);
    }

    [Fact]
    public void Calculate_UnchangedBalance_IsNoChange()
    {
        // Arrange: paid exactly what was charged.
        var ledger = CreditCardDebtCalculator.Calculate(50_000m, SeptemberCutoff,
            [Statement(OctoberCutoff, 50_000m)],
            [Payment(new DateOnly(2026, 10, 10), 7_500m)]);

        // Assert
        var period = ledger.Periods.Single();
        period.EstimatedNetActivity.Should().Be(7_500m);
        period.NetDebtMovement.Should().Be(0m);
        period.DebtStatus.Should().Be(DebtStatus.NoChange);
    }

    [Fact]
    public void Calculate_FullHistoryTable_MatchesTheSpecifiedPeriodsAndCountsEachPaymentOnce()
    {
        // Arrange: Sep 100k baseline; Oct 105k (paid 10k); Nov 95k (paid 20k); Dec 88k (paid 15k).
        var statements = new[] { Statement(DecemberCutoff, 88_000m), Statement(OctoberCutoff, 105_000m), Statement(NovemberCutoff, 95_000m) };
        var payments = new[]
        {
            Payment(new DateOnly(2026, 10, 15), 10_000m),
            Payment(new DateOnly(2026, 11, 15), 20_000m),
            Payment(new DateOnly(2026, 12, 15), 15_000m)
        };

        // Act
        var ledger = CreditCardDebtCalculator.Calculate(100_000m, SeptemberCutoff, statements, payments);

        // Assert: periods come out in cutoff order whatever order the statements were given in.
        ledger.Periods.Select(p => (p.OpeningBalance, p.TotalPayments, p.EstimatedNetActivity, p.ClosingBalance, p.NetDebtMovement))
            .Should().Equal(
                (100_000m, 10_000m, 15_000m, 105_000m, 5_000m),
                (105_000m, 20_000m, 10_000m, 95_000m, -10_000m),
                (95_000m, 15_000m, 8_000m, 88_000m, -7_000m));
        ledger.Periods.Select(p => p.IsLatest).Should().Equal(false, false, true);
        ledger.Periods.Sum(p => p.TotalPayments).Should().Be(payments.Sum(p => p.Amount));
        ledger.CurrentOutstanding.Should().Be(88_000m);
        ledger.DebtReduction.Should().Be(12_000m);
        ledger.DebtReductionPercent.Should().Be(12m);
    }

    [Fact]
    public void Calculate_PaymentOnACutoffDate_CountsTowardThatStatementAndTheDayAfterTowardTheNext()
    {
        // Arrange
        var onCutoff = Payment(OctoberCutoff, 1_000m);
        var dayAfter = Payment(OctoberCutoff.AddDays(1), 2_000m);

        // Act
        var ledger = CreditCardDebtCalculator.Calculate(10_000m, SeptemberCutoff,
            [Statement(OctoberCutoff, 9_000m), Statement(NovemberCutoff, 7_000m)],
            [onCutoff, dayAfter]);

        // Assert
        ledger.Periods[0].TotalPayments.Should().Be(1_000m);
        ledger.Periods[1].TotalPayments.Should().Be(2_000m);
    }

    [Fact]
    public void Calculate_PaymentOnOrBeforeTheInitialBalanceDate_IsNotCounted()
    {
        // Arrange: the initial balance already reflects it.
        var ledger = CreditCardDebtCalculator.Calculate(10_000m, SeptemberCutoff,
            [Statement(OctoberCutoff, 9_000m)],
            [Payment(SeptemberCutoff, 5_000m), Payment(SeptemberCutoff.AddDays(-3), 1_000m)]);

        // Assert
        ledger.Periods.Single().TotalPayments.Should().Be(0m);
        ledger.CountedPayments.Should().BeEmpty();
        ledger.CurrentOutstanding.Should().Be(9_000m);
    }

    [Fact]
    public void Calculate_IncompletePeriod_KeepsPaymentsAfterTheLatestStatementOutOfCompletedPeriods()
    {
        // Arrange
        var latest = Statement(OctoberCutoff, 105_000m);
        var ledger = CreditCardDebtCalculator.Calculate(100_000m, SeptemberCutoff,
            [latest],
            [Payment(new DateOnly(2026, 10, 15), 10_000m), Payment(new DateOnly(2026, 11, 5), 6_000m), Payment(new DateOnly(2026, 11, 12), 4_000m)]);

        // Assert
        ledger.Periods.Single().TotalPayments.Should().Be(10_000m);
        ledger.Periods.Single().IsLatest.Should().BeTrue();
        ledger.OpenPeriod.SinceDate.Should().Be(OctoberCutoff);
        ledger.OpenPeriod.LatestStatementId.Should().Be(latest.StatementId);
        ledger.OpenPeriod.OpeningBalance.Should().Be(105_000m);
        ledger.OpenPeriod.PaymentsSoFar.Should().Be(10_000m);
        ledger.OpenPeriod.PaymentCount.Should().Be(2);
        ledger.LatestStatementBalance.Should().Be(105_000m);
        ledger.CurrentOutstanding.Should().Be(95_000m);
    }

    [Fact]
    public void Calculate_AfterAHistoricalPaymentIsChanged_RecalculatesBothAffectedPeriods()
    {
        // Arrange
        var paymentId = Guid.NewGuid();
        var statements = new[] { Statement(OctoberCutoff, 105_000m), Statement(NovemberCutoff, 95_000m) };
        var before = CreditCardDebtCalculator.Calculate(100_000m, SeptemberCutoff, statements,
            [Payment(new DateOnly(2026, 10, 15), 10_000m, paymentId), Payment(new DateOnly(2026, 11, 15), 20_000m)]);

        // Act: the October payment was really 12,000 and made on November 2.
        var after = CreditCardDebtCalculator.Calculate(100_000m, SeptemberCutoff, statements,
            [Payment(new DateOnly(2026, 11, 2), 12_000m, paymentId), Payment(new DateOnly(2026, 11, 15), 20_000m)]);

        // Assert
        before.Periods[0].EstimatedNetActivity.Should().Be(15_000m);
        before.Periods[1].EstimatedNetActivity.Should().Be(10_000m);
        after.Periods[0].TotalPayments.Should().Be(0m);
        after.Periods[0].EstimatedNetActivity.Should().Be(5_000m);
        after.Periods[1].TotalPayments.Should().Be(32_000m);
        after.Periods[1].EstimatedNetActivity.Should().Be(22_000m);
        // Balances come from the statements, so movements are unchanged.
        after.Periods.Select(p => p.NetDebtMovement).Should().Equal(before.Periods.Select(p => p.NetDebtMovement));
    }

    [Fact]
    public void Calculate_AfterAHistoricalStatementIsChanged_RecalculatesItAndTheFollowingPeriod()
    {
        // Arrange
        var payments = new[] { Payment(new DateOnly(2026, 10, 15), 10_000m), Payment(new DateOnly(2026, 11, 15), 20_000m) };

        // Act: October's closing balance corrected from 105,000 to 103,000.
        var ledger = CreditCardDebtCalculator.Calculate(100_000m, SeptemberCutoff,
            [Statement(OctoberCutoff, 103_000m), Statement(NovemberCutoff, 95_000m)], payments);

        // Assert
        ledger.Periods[0].EstimatedNetActivity.Should().Be(13_000m);
        ledger.Periods[0].NetDebtMovement.Should().Be(3_000m);
        ledger.Periods[1].OpeningBalance.Should().Be(103_000m);
        ledger.Periods[1].EstimatedNetActivity.Should().Be(12_000m);
        ledger.Periods[1].NetDebtMovement.Should().Be(-8_000m);
    }

    [Fact]
    public void SyncPeriods_ChainsEachStatementToThePreviousClosingBalanceAndCutoff()
    {
        // Arrange: stored openings are stale after October was corrected and the initial balance changed.
        var october = new Domain.Entities.CreditCardStatement { PeriodEndDate = OctoberCutoff, OpeningBalance = 100_000m, ClosingBalance = 103_000m };
        var november = new Domain.Entities.CreditCardStatement { PeriodEndDate = NovemberCutoff, OpeningBalance = 105_000m, ClosingBalance = 95_000m };

        // Act
        var changed = CreditCardDebtCalculator.SyncPeriods(99_000m, SeptemberCutoff, [november, october]);

        // Assert
        changed.Should().BeTrue();
        october.OpeningBalance.Should().Be(99_000m);
        november.OpeningBalance.Should().Be(103_000m);
        CreditCardDebtCalculator.SyncPeriods(99_000m, SeptemberCutoff, [november, october]).Should().BeFalse();
    }

    [Fact]
    public void Calculate_KeepsCentPrecision()
    {
        // Act
        var ledger = CreditCardDebtCalculator.Calculate(10_000.10m, SeptemberCutoff,
            [Statement(OctoberCutoff, 10_250.35m)],
            [Payment(new DateOnly(2026, 10, 3), 0.1m), Payment(new DateOnly(2026, 10, 4), 0.2m)]);

        // Assert: 10,250.35 - 10,000.10 + 0.30, with no binary floating-point drift.
        ledger.Periods.Single().EstimatedNetActivity.Should().Be(250.55m);
    }

    [Fact]
    public void FindStatementFor_ReturnsTheFirstStatementWhoseCutoffIsOnOrAfterThePayment()
    {
        // Arrange
        var october = Statement(OctoberCutoff, 1m);
        var november = Statement(NovemberCutoff, 1m);
        var statements = new List<LedgerStatement> { november, october };

        // Act + Assert
        CreditCardDebtCalculator.FindStatementFor(new DateOnly(2026, 10, 2), SeptemberCutoff, statements).Should().Be(october);
        CreditCardDebtCalculator.FindStatementFor(OctoberCutoff, SeptemberCutoff, statements).Should().Be(october);
        CreditCardDebtCalculator.FindStatementFor(new DateOnly(2026, 11, 1), SeptemberCutoff, statements).Should().Be(november);
        CreditCardDebtCalculator.FindStatementFor(new DateOnly(2026, 12, 1), SeptemberCutoff, statements).Should().BeNull();
        CreditCardDebtCalculator.FindStatementFor(SeptemberCutoff, SeptemberCutoff, statements).Should().BeNull();
    }

    [Theory]
    [InlineData(12_000, 100_000, 12)]
    [InlineData(-5_000, 100_000, -5)]
    [InlineData(1, 3, 33.33)]
    public void Percent_RoundsToTwoDecimals(decimal part, decimal whole, decimal expected)
        => CreditCardDebtCalculator.Percent(part, whole).Should().Be(expected);

    [Fact]
    public void Percent_WithNoInitialDebt_IsNull()
        => CreditCardDebtCalculator.Percent(0m, 0m).Should().BeNull();

    // ---- Installment conversions ----

    private static readonly DateOnly Today = new(2026, 12, 10);

    private static LedgerStatement StatementWithBreakdown(DateOnly cutoff, decimal closing, decimal? purchases = null, decimal? interest = null, decimal? fees = null, decimal? refunds = null, decimal? other = null)
        => new(Guid.NewGuid(), cutoff.AddDays(5), new DateOnly(cutoff.Year, cutoff.Month, 1), cutoff, closing, "", new StatementBreakdown(purchases, interest, fees, refunds, other));

    // 100,000 converted on Oct 12 into 10 monthly charges of 10,000 (0%), the first on Oct 20.
    private static LedgerInstallmentPlan TenMonthPlan(DateOnly? conversion = null, DateOnly? firstBilling = null, DateOnly? preTermination = null)
        => new(Guid.NewGuid(), conversion ?? new DateOnly(2026, 10, 12), 100_000m, 10, 10_000m, 0m, firstBilling ?? new DateOnly(2026, 10, 20), preTermination);

    // The example: previous SOA 120,000; paid 20,000; spent 30,000; converted 100,000, first charge on this SOA.
    // SOA = 120,000 - 20,000 + 30,000 - 100,000 + 10,000 = 40,000.
    // November: paid 40,000; spent 5,000; second charge 10,000. SOA = 15,000.
    private static CreditCardLedger ExampleLedger(bool withBreakdown = true)
    {
        var statements = withBreakdown
            ? new[] { StatementWithBreakdown(OctoberCutoff, 40_000m, purchases: 30_000m), StatementWithBreakdown(NovemberCutoff, 15_000m, purchases: 5_000m) }
            : new[] { Statement(OctoberCutoff, 40_000m), Statement(NovemberCutoff, 15_000m) };
        var payments = new[] { Payment(new DateOnly(2026, 10, 10), 20_000m), Payment(new DateOnly(2026, 11, 15), 40_000m) };
        return CreditCardDebtCalculator.Calculate(120_000m, SeptemberCutoff, statements, payments, [TenMonthPlan()], Today);
    }

    [Fact]
    public void Calculate_Conversion_SoaDropsButActualDebtIncreases_MatchesTheExample()
    {
        // Act
        var october = ExampleLedger().Periods[0];

        // Assert: bank SOA view
        october.OpeningBalance.Should().Be(120_000m);
        october.ClosingBalance.Should().Be(40_000m);
        october.NetDebtMovement.Should().Be(-80_000m);

        // Assert: actual debt view
        october.TotalPayments.Should().Be(20_000m);
        october.InstallmentConversions.Should().Be(100_000m);
        october.InstallmentConversionCount.Should().Be(1);
        october.InstallmentPrincipalBilled.Should().Be(10_000m);
        october.InstallmentInterestBilled.Should().Be(0m);
        october.EstimatedNetActivity.Should().Be(30_000m);
        october.AdjustedDebtMovement.Should().Be(10_000m);
        october.DebtStatus.Should().Be(DebtStatus.Increased);
        october.ReconciliationDifference.Should().Be(0m);
        october.InstallmentBalance.Should().Be(90_000m);
        october.TotalDebt.Should().Be(130_000m);
    }

    [Fact]
    public void Calculate_MonthAfterConversion_PaymentCoveringTheInstallmentChargeIsCountedOnce()
    {
        // Act
        var november = ExampleLedger().Periods[1];

        // Assert: SOA down 25,000; actual debt down 35,000 (40,000 paid - 5,000 spent); the 10,000 charge is neither.
        november.NetDebtMovement.Should().Be(-25_000m);
        november.InstallmentConversions.Should().Be(0m);
        november.InstallmentPrincipalBilled.Should().Be(10_000m);
        november.EstimatedNetActivity.Should().Be(5_000m);
        november.AdjustedDebtMovement.Should().Be(-35_000m);
        november.DebtStatus.Should().Be(DebtStatus.Decreased);
        november.ReconciliationDifference.Should().Be(0m);
        november.TotalDebt.Should().Be(95_000m);
    }

    [Fact]
    public void Calculate_Conversion_TotalDebtAndDebtReductionIncludeTheUnbilledInstallments()
    {
        // Act
        var ledger = ExampleLedger();

        // Assert: Dec 10, before the third charge on Dec 20.
        ledger.InitialTotalDebt.Should().Be(120_000m);
        ledger.CurrentOutstanding.Should().Be(15_000m);
        ledger.InstallmentBalance.Should().Be(80_000m);
        ledger.CurrentTotalDebt.Should().Be(95_000m);
        ledger.RemainingInstallmentObligation.Should().Be(80_000m);
        ledger.DebtReduction.Should().Be(25_000m);
        ledger.Periods.Sum(x => x.AdjustedDebtMovement).Should().Be(ledger.CurrentTotalDebt - ledger.InitialTotalDebt);
    }

    [Fact]
    public void Calculate_ConversionWithoutBreakdown_DerivesTheSameAdjustedMovement()
    {
        // Act
        var october = ExampleLedger(withBreakdown: false).Periods[0];

        // Assert
        october.HasBreakdown.Should().BeFalse();
        october.Purchases.Should().BeNull();
        october.ReconciliationDifference.Should().BeNull();
        october.EstimatedNetActivity.Should().Be(30_000m);
        october.AdjustedDebtMovement.Should().Be(10_000m);
        october.DebtStatus.Should().Be(DebtStatus.Increased);
    }

    [Fact]
    public void Calculate_BreakdownThatDoesNotMatchTheSoa_ReportsTheDifference()
    {
        // Arrange: purchases entered as 25,000 when the SOA implies 30,000.
        var statements = new[] { StatementWithBreakdown(OctoberCutoff, 40_000m, purchases: 25_000m) };

        // Act
        var october = CreditCardDebtCalculator.Calculate(120_000m, SeptemberCutoff, statements, [Payment(new DateOnly(2026, 10, 10), 20_000m)], [TenMonthPlan()], Today).Periods[0];

        // Assert: the SOA-based figures stand; the breakdown is flagged.
        october.ReconciliationDifference.Should().Be(5_000m);
        october.AdjustedDebtMovement.Should().Be(10_000m);
    }

    [Fact]
    public void Calculate_FullBreakdown_ReconcilesPurchasesInterestFeesRefundsAndOther()
    {
        // Arrange: 50,000 → +8,000 purchases +1,200 interest +500 fees -700 refunds +100 other - 3,000 paid = 56,100.
        var statements = new[] { StatementWithBreakdown(OctoberCutoff, 56_100m, 8_000m, 1_200m, 500m, 700m, 100m) };

        // Act
        var october = CreditCardDebtCalculator.Calculate(50_000m, SeptemberCutoff, statements, [Payment(new DateOnly(2026, 10, 10), 3_000m)], [], Today).Periods[0];

        // Assert
        october.HasBreakdown.Should().BeTrue();
        october.ReconciliationDifference.Should().Be(0m);
        october.AdjustedDebtMovement.Should().Be(6_100m);
        october.AdjustedDebtMovement.Should().Be(october.NetDebtMovement);
    }

    [Fact]
    public void Calculate_InstallmentInterestAndFees_AreTheOnlyPartOfTheChargesThatIncreaseTheDebt()
    {
        // Arrange: 12,000 over 12 months at 1,100 (100 interest each), 500 processing fee, no other activity.
        // SOA = 50,000 - 12,000 + 1,100 + 500 = 39,600.
        var plan = new LedgerInstallmentPlan(Guid.NewGuid(), new DateOnly(2026, 10, 5), 12_000m, 12, 1_100m, 500m, new DateOnly(2026, 10, 20));
        var statements = new[] { StatementWithBreakdown(OctoberCutoff, 39_600m, purchases: 0m) };

        // Act
        var october = CreditCardDebtCalculator.Calculate(50_000m, SeptemberCutoff, statements, [], [plan], Today).Periods[0];

        // Assert
        october.NetDebtMovement.Should().Be(-10_400m);
        october.InstallmentInterestBilled.Should().Be(100m);
        october.InstallmentFeesBilled.Should().Be(500m);
        october.AdjustedDebtMovement.Should().Be(600m);
        october.EstimatedNetActivity.Should().Be(600m);
        october.ReconciliationDifference.Should().Be(0m);
    }

    [Fact]
    public void Calculate_PlanConvertedBeforeTheInitialBalance_IsPartOfTheStartingDebtNotAConversion()
    {
        // Arrange: converted Aug 1, charges from Aug 20; the Aug and Sep charges are already in the 50,000.
        var plan = TenMonthPlan(new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 20));
        var statements = new[] { Statement(OctoberCutoff, 60_000m) };

        // Act
        var ledger = CreditCardDebtCalculator.Calculate(50_000m, SeptemberCutoff, statements, [], [plan], Today);

        // Assert
        ledger.InitialInstallmentBalance.Should().Be(80_000m);
        ledger.InitialTotalDebt.Should().Be(130_000m);
        ledger.CountedConversions.Should().BeEmpty();
        var october = ledger.Periods.Single();
        october.InstallmentConversions.Should().Be(0m);
        october.InstallmentPrincipalBilled.Should().Be(10_000m);
        october.AdjustedDebtMovement.Should().Be(0m);
        october.DebtStatus.Should().Be(DebtStatus.NoChange);
        ledger.InstallmentPlans.Single().IsPreExisting.Should().BeTrue();
    }

    [Fact]
    public void Calculate_PreTermination_MovesTheRemainingPrincipalOntoTheSoaWithoutChangingTheDebt()
    {
        // Arrange: pre-terminated Nov 5; SOA Nov = 40,000 + 90,000 = 130,000 with nothing else.
        var plan = TenMonthPlan(preTermination: new DateOnly(2026, 11, 5));
        var statements = new[] { Statement(OctoberCutoff, 40_000m), Statement(NovemberCutoff, 130_000m) };

        // Act
        var ledger = CreditCardDebtCalculator.Calculate(120_000m, SeptemberCutoff, statements, [Payment(new DateOnly(2026, 10, 10), 20_000m)], [plan], Today);

        // Assert
        var november = ledger.Periods[1];
        november.NetDebtMovement.Should().Be(90_000m);
        november.InstallmentPrincipalBilled.Should().Be(90_000m);
        november.AdjustedDebtMovement.Should().Be(0m);
        ledger.InstallmentBalance.Should().Be(0m);
        ledger.InstallmentPlans.Single().Status.Should().Be(InstallmentPlanStatus.PreTerminated);
    }

    [Fact]
    public void Calculate_ConversionInTheOpenPeriod_LowersTheCardBalanceButNotTheTotalDebt()
    {
        // Arrange: no statement yet; 100,000 converted Oct 12, first charge Nov 20; today Nov 1.
        var plan = TenMonthPlan(firstBilling: new DateOnly(2026, 11, 20));

        // Act
        var ledger = CreditCardDebtCalculator.Calculate(120_000m, SeptemberCutoff, [], [], [plan], new DateOnly(2026, 11, 1));

        // Assert
        ledger.OpenPeriod.InstallmentConversionsSoFar.Should().Be(100_000m);
        ledger.CurrentOutstanding.Should().Be(20_000m);
        ledger.InstallmentBalance.Should().Be(100_000m);
        ledger.CurrentTotalDebt.Should().Be(120_000m);
        ledger.OpenPeriod.AdjustedDebtMovementSoFar.Should().Be(0m);
        ledger.DebtReduction.Should().Be(0m);
    }

    // ---- Which bill a payment settles ----

    // Sep 30 baseline 100,000; Oct SOA 60,000; Nov SOA 45,000. Oct 10 pays the baseline; Nov 5 pays October.
    private static (LedgerStatement October, LedgerStatement November, LedgerPayment[] Payments) BillScenario(Guid? novemberPaymentPays = null)
    {
        var october = Statement(OctoberCutoff, 60_000m);
        var november = Statement(NovemberCutoff, 45_000m);
        var payments = new[] { Payment(new DateOnly(2026, 10, 10), 50_000m), new LedgerPayment(Guid.NewGuid(), new DateOnly(2026, 11, 5), 20_000m, novemberPaymentPays) };
        return (october, november, payments);
    }

    [Fact]
    public void Calculate_PaymentsSettleTheLatestStatementBeforeThemByDefault()
    {
        // Arrange
        var (october, november, payments) = BillScenario();

        // Act
        var ledger = CreditCardDebtCalculator.Calculate(100_000m, SeptemberCutoff, [october, november], payments, [], Today);

        // Assert
        ledger.PaidTowardInitialBalance.Should().Be(50_000m);
        ledger.Periods[0].PaidTowardStatement.Should().Be(20_000m);
        // October is not the latest SOA: its unpaid part is already in November's balance.
        ledger.Periods[0].CarriedToNextStatement.Should().Be(40_000m);
        ledger.Periods[0].AmountLeftToPay.Should().Be(0m);
        ledger.Periods[1].AmountLeftToPay.Should().Be(45_000m);
        ledger.Periods[0].IsFullyPaid.Should().BeFalse();
        ledger.Periods[1].PaidTowardStatement.Should().Be(0m);
    }

    [Fact]
    public void Calculate_PickedStatement_ChangesOnlyWhichBillIsPaidNeverTheBalances()
    {
        // Arrange: the same Nov 5 payment untagged, tagged to October, and tagged to November.
        var (october, november, untagged) = BillScenario();
        var tagged = new[] { untagged[0], untagged[1] with { PaysStatementId = october.StatementId } };
        var taggedToNovember = new[] { untagged[0], untagged[1] with { PaysStatementId = november.StatementId } };

        // Act
        var before = CreditCardDebtCalculator.Calculate(100_000m, SeptemberCutoff, [october, november], untagged, [], Today);
        var withTag = CreditCardDebtCalculator.Calculate(100_000m, SeptemberCutoff, [october, november], tagged, [], Today);
        var otherTag = CreditCardDebtCalculator.Calculate(100_000m, SeptemberCutoff, [october, november], taggedToNovember, [], Today);

        // Assert: every balance figure is identical whatever the tag says.
        foreach (var ledger in new[] { withTag, otherTag })
        {
            ledger.Periods.Select(p => (p.TotalPayments, p.EstimatedNetActivity, p.NetDebtMovement, p.AdjustedDebtMovement, p.DebtStatus))
                .Should().Equal(before.Periods.Select(p => (p.TotalPayments, p.EstimatedNetActivity, p.NetDebtMovement, p.AdjustedDebtMovement, p.DebtStatus)));
            ledger.CurrentOutstanding.Should().Be(before.CurrentOutstanding);
            ledger.DebtReduction.Should().Be(before.DebtReduction);
        }

        // Only the bill attribution moves.
        withTag.Periods[0].PaidTowardStatement.Should().Be(20_000m);
        otherTag.Periods[0].PaidTowardStatement.Should().Be(0m);
        otherTag.Periods[1].PaidTowardStatement.Should().Be(20_000m);
    }

    [Fact]
    public void Calculate_Conversion_SettlesPartOfTheBillItWasTakenFrom()
    {
        // Act: 120,000 baseline; 20,000 paid Oct 10 and 100,000 converted Oct 12; October SOA 40,000 paid Nov 15.
        var ledger = ExampleLedger();

        // Assert
        ledger.PaidTowardInitialBalance.Should().Be(20_000m);
        ledger.ConvertedFromInitialBalance.Should().Be(100_000m);
        var october = ledger.Periods[0];
        october.PaidTowardStatement.Should().Be(40_000m);
        october.ConvertedFromStatement.Should().Be(0m);
        october.IsFullyPaid.Should().BeTrue();
        october.AmountLeftToPay.Should().Be(0m);
    }

    [Fact]
    public void FindBillPaidBy_PickedStatementWins_ElseTheLatestBefore_ElseTheInitialBalance()
    {
        // Arrange
        var october = Statement(OctoberCutoff, 1m);
        var november = Statement(NovemberCutoff, 1m);
        var statements = new[] { november, october };

        // Act + Assert
        CreditCardDebtCalculator.FindBillPaidBy(Payment(new DateOnly(2026, 12, 3), 1m), SeptemberCutoff, statements).Should().Be(new PaidBill(november, false, false));
        CreditCardDebtCalculator.FindBillPaidBy(new LedgerPayment(Guid.NewGuid(), new DateOnly(2026, 12, 3), 1m, october.StatementId), SeptemberCutoff, statements).Should().Be(new PaidBill(october, false, true));
        CreditCardDebtCalculator.FindBillPaidBy(Payment(new DateOnly(2026, 10, 15), 1m), SeptemberCutoff, statements).Should().Be(new PaidBill(null, true, false));
        CreditCardDebtCalculator.FindBillPaidBy(Payment(SeptemberCutoff, 1m), SeptemberCutoff, statements).Should().Be(new PaidBill(null, false, false));
    }

    [Fact]
    public void Calculate_WithoutInstallments_AdjustedMovementEqualsTheSoaDifference()
    {
        // Arrange: the existing October example (100,000 → 105,000, 10,000 paid).
        var statements = new[] { Statement(OctoberCutoff, 105_000m) };
        var payments = new[] { Payment(new DateOnly(2026, 10, 15), 10_000m) };

        // Act
        var period = CreditCardDebtCalculator.Calculate(100_000m, SeptemberCutoff, statements, payments).Periods.Single();

        // Assert
        period.AdjustedDebtMovement.Should().Be(period.NetDebtMovement);
        period.EstimatedNetActivity.Should().Be(15_000m);
        period.InstallmentBalance.Should().Be(0m);
        period.TotalDebt.Should().Be(105_000m);
    }

    // The BDO sample history: SOAs arrive on the 20th (cutoff) and are due on the 14th of the next month. The August SOA
    // is the starting balance and was converted in full to a 6-month installment billed from the September SOA.
    [Fact]
    public void Calculate_MonthlySoaHistoryWithAConvertedStartingBalance_ChainsSoasWithoutDoubleCounting()
    {
        // Arrange
        var august = new DateOnly(2026, 8, 20);
        var plan = new LedgerInstallmentPlan(Guid.NewGuid(), new DateOnly(2026, 8, 25), 51_926m, 6, 9_111.31m, 0m, new DateOnly(2026, 9, 20));
        var september = new LedgerStatement(Guid.NewGuid(), new DateOnly(2026, 9, 20), new DateOnly(2026, 8, 21), new DateOnly(2026, 9, 20), 30_647.10m);
        var october = new LedgerStatement(Guid.NewGuid(), new DateOnly(2026, 10, 20), new DateOnly(2026, 9, 21), new DateOnly(2026, 10, 20), 73_001.67m);
        var november = new LedgerStatement(Guid.NewGuid(), new DateOnly(2026, 11, 20), new DateOnly(2026, 10, 21), new DateOnly(2026, 11, 20), 119_380.75m);
        var payments = new[] { Payment(new DateOnly(2026, 10, 2), 30_647.10m), Payment(new DateOnly(2026, 11, 8), 12_000m) };

        // Act
        var ledger = CreditCardDebtCalculator.Calculate(51_926m, august, [september, october, november], payments, [plan], new DateOnly(2026, 11, 27), paymentDueDay: 14);

        // Assert: the August SOA was settled by the conversion, not by a payment.
        ledger.ConvertedFromInitialBalance.Should().Be(51_926m);
        ledger.PaidTowardInitialBalance.Should().Be(0m);

        var (sep, oct, nov) = (ledger.Periods[0], ledger.Periods[1], ledger.Periods[2]);
        sep.PeriodStartDate.Should().Be(new DateOnly(2026, 8, 21));
        sep.DueDate.Should().Be(new DateOnly(2026, 10, 14));
        sep.OpeningBalance.Should().Be(51_926m);
        sep.TotalPayments.Should().Be(0m);
        sep.InstallmentConversions.Should().Be(51_926m);
        sep.InstallmentPrincipalBilled.Should().Be(8_654.33m);
        sep.InstallmentInterestBilled.Should().Be(456.98m);
        sep.NetDebtMovement.Should().Be(-21_278.90m);
        sep.EstimatedNetActivity.Should().Be(21_992.77m);
        sep.AdjustedDebtMovement.Should().Be(21_992.77m);
        sep.TotalDebt.Should().Be(73_918.77m);
        sep.PaidTowardStatement.Should().Be(30_647.10m);
        sep.IsFullyPaid.Should().BeTrue();

        // The Oct 2 payment for the September SOA is posted in the October cycle (Sep 21 – Oct 20) only.
        oct.DueDate.Should().Be(new DateOnly(2026, 11, 14));
        oct.OpeningBalance.Should().Be(30_647.10m);
        oct.TotalPayments.Should().Be(30_647.10m);
        oct.EstimatedNetActivity.Should().Be(64_347.34m);
        oct.AdjustedDebtMovement.Should().Be(33_700.24m);
        oct.TotalDebt.Should().Be(107_619.01m);
        oct.PaidTowardStatement.Should().Be(12_000m);
        // The unpaid ₱61,001.67 is inside the November balance, so it is carried, not "left to pay" a second time.
        oct.CarriedToNextStatement.Should().Be(61_001.67m);
        oct.AmountLeftToPay.Should().Be(0m);

        nov.DueDate.Should().Be(new DateOnly(2026, 12, 14));
        nov.OpeningBalance.Should().Be(73_001.67m);
        nov.TotalPayments.Should().Be(12_000m);
        nov.EstimatedNetActivity.Should().Be(49_724.75m);
        nov.AdjustedDebtMovement.Should().Be(37_724.75m);
        nov.InstallmentBalance.Should().Be(25_963.01m);
        nov.TotalDebt.Should().Be(145_343.76m);
        nov.PaidTowardStatement.Should().Be(0m);
        nov.AmountLeftToPay.Should().Be(119_380.75m);
        nov.CarriedToNextStatement.Should().Be(0m);

        ledger.CurrentOutstanding.Should().Be(119_380.75m);
        ledger.CurrentTotalDebt.Should().Be(145_343.76m);
        // Total debt went from ₱51,926 to ₱145,343.76: the sum of the three actual movements.
        (sep.AdjustedDebtMovement + oct.AdjustedDebtMovement + nov.AdjustedDebtMovement).Should().Be(145_343.76m - 51_926m);
    }

    [Theory]
    [InlineData(2026, 10, 20, 14, 2026, 11, 14)] // due next month
    [InlineData(2026, 10, 5, 25, 2026, 10, 25)]  // due later the same month
    [InlineData(2026, 1, 3, 31, 2026, 1, 31)]
    [InlineData(2026, 1, 31, 30, 2026, 2, 28)]   // clamped to a short month
    public void DueDate_IsTheFirstDueDayAfterTheStatementDate(int year, int month, int day, int dueDay, int dueYear, int dueMonth, int dueDayOfMonth)
        => CreditCardDebtCalculator.DueDate(new DateOnly(year, month, day), dueDay).Should().Be(new DateOnly(dueYear, dueMonth, dueDayOfMonth));
}
