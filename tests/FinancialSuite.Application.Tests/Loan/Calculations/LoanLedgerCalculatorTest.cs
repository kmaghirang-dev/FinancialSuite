using System;
using System.Linq;
using FluentAssertions;
using JetBrains.Annotations;
using FinancialSuite.Application.Loan.Calculations;
using FinancialSuite.Domain.Constants;
using Xunit;
using static FinancialSuite.Application.Tests.Loan.LoanTestData;

namespace FinancialSuite.Application.Tests.Loan.Calculations;

[TestSubject(typeof(LoanLedgerCalculator))]
public class LoanLedgerCalculatorTest
{
    // Jan 20,000 (overpaid), Feb covered by advance, Mar 10,000, Apr 15,000 (overpaid), May 3,000 + 5,000 advance
    // (underpaid), Jun nothing (overdue), Jul upcoming. Today is Jul 1.
    private static (Domain.Entities.Loan Loan, LoanLedger Ledger) Example()
    {
        var loan = NewLoan(autoDeduct: true, termMonths: 7);
        Pay(loan, 1, 20_000m, new DateOnly(2026, 1, 20));
        Pay(loan, 3, 10_000m, new DateOnly(2026, 3, 20));
        Pay(loan, 4, 15_000m, new DateOnly(2026, 4, 20));
        Pay(loan, 5, 3_000m, new DateOnly(2026, 5, 20));
        var today = new DateOnly(2026, 7, 1);
        LoanAllocator.Recalculate(loan, today, "a");
        return (loan, LoanLedgerCalculator.Calculate(loan, today));
    }

    [Fact]
    public void Calculate_MonthlyBreakdown_ShowsStatusDifferenceAndStillDue()
    {
        // Act
        var periods = Example().Ledger.Periods;

        // Assert
        periods.Select(x => x.Status).Should().Equal(
            LoanPeriodStatuses.Overpaid, LoanPeriodStatuses.CoveredByAdvance, LoanPeriodStatuses.Paid,
            LoanPeriodStatuses.Overpaid, LoanPeriodStatuses.Underpaid, LoanPeriodStatuses.NotPaid, LoanPeriodStatuses.Upcoming);
        periods.Select(x => x.Difference).Should().Equal(10_000m, 0m, 0m, 5_000m, -2_000m, -10_000m, null);
        periods.Select(x => x.StillDue).Should().Equal(0m, 0m, 0m, 0m, 2_000m, 10_000m, 10_000m);
        periods.Select(x => x.AdvanceUsed).Should().Equal(0m, 10_000m, 0m, 0m, 5_000m, 0m, 0m);
        periods.Select(x => x.AdvanceBalance).Should().Equal(10_000m, 0m, 0m, 5_000m, 0m, 0m, 0m);
        periods.Single(x => x.IsCurrent).PeriodNumber.Should().Be(7);
    }

    [Fact]
    public void Calculate_Summary_MonthsPaidBalanceAndAheadBehind()
    {
        // Act
        var ledger = Example().Ledger;

        // Assert
        ledger.MonthsPaid.Should().Be(4);
        ledger.RemainingMonths.Should().Be(3);
        ledger.ProgressPercent.Should().Be(57.14m);
        ledger.TotalPaid.Should().Be(48_000m);
        ledger.RemainingBalance.Should().Be(70_000m - 48_000m);
        ledger.AdvanceBalance.Should().Be(0m);
        ledger.RequiredToDate.Should().Be(60_000m);
        ledger.AheadBehind.Should().Be(-12_000m);
        ledger.OverdueAmount.Should().Be(12_000m);
        ledger.OverdueMonths.Should().Be(2);
        ledger.NextDue!.PeriodNumber.Should().Be(5);
    }

    [Fact]
    public void Calculate_AdvanceBalance_CountsFullMonthsAheadAndLeftover()
    {
        // Arrange
        var loan = NewLoan(autoDeduct: true);
        Pay(loan, 1, 35_000m, new DateOnly(2026, 1, 20));
        var today = new DateOnly(2026, 1, 21);
        LoanAllocator.Recalculate(loan, today, "a");

        // Act
        var ledger = LoanLedgerCalculator.Calculate(loan, today);

        // Assert
        ledger.AdvanceBalance.Should().Be(25_000m);
        ledger.MonthsInAdvance.Should().Be(2);
        ledger.AdvanceLeftover.Should().Be(5_000m);
        ledger.AheadBehind.Should().Be(35_000m);
        ledger.Periods.First().Status.Should().Be(LoanPeriodStatuses.Overpaid);
    }

    [Fact]
    public void NextUnpaidPeriod_SkipsMonthsAlreadyCovered()
    {
        // Arrange
        var (loan, _) = Example();

        // Act & Assert
        LoanLedgerCalculator.NextUnpaidPeriod(loan).Should().Be(5);
    }

    [Fact]
    public void Calculate_WithdrawalsAndDeposits_ChangeAdvanceAndAheadBehind()
    {
        // Arrange: 15,000 ahead in January, 12,000 withdrawn and 2,000 put back before February is due.
        var loan = NewLoan(autoDeduct: false);
        Pay(loan, 1, 25_000m, new DateOnly(2026, 1, 20));
        Adjust(loan, LoanAdjustmentTypes.Withdrawal, 12_000m, new DateOnly(2026, 2, 1));
        Adjust(loan, LoanAdjustmentTypes.Deposit, 2_000m, new DateOnly(2026, 2, 10));
        var today = new DateOnly(2026, 2, 11);
        LoanAllocator.Recalculate(loan, today, "a");

        // Act
        var ledger = LoanLedgerCalculator.Calculate(loan, today);

        // Assert
        ledger.AdvanceBalance.Should().Be(5_000m);
        ledger.TotalWithdrawn.Should().Be(12_000m);
        ledger.TotalDeposited.Should().Be(2_000m);
        ledger.AheadBehind.Should().Be(25_000m + 2_000m - 12_000m - 10_000m);
        ledger.Periods[1].Withdrawn.Should().Be(12_000m);
        ledger.Periods[1].Deposited.Should().Be(2_000m);
    }

    [Fact]
    public void Calculate_ExtraCancelledByWithdrawalInSameMonth_IsPaidNotOverpaid()
    {
        // Arrange: February is paid 3,000 extra, but 10,000 is withdrawn before it is due; March is paid 3,000 extra with only 2,000 withdrawn.
        var loan = NewLoan(autoDeduct: false);
        Pay(loan, 1, 25_000m, new DateOnly(2026, 1, 20));
        Pay(loan, 2, 13_000m, new DateOnly(2026, 2, 20));
        Adjust(loan, LoanAdjustmentTypes.Withdrawal, 10_000m, new DateOnly(2026, 2, 21));
        Pay(loan, 3, 13_000m, new DateOnly(2026, 3, 20));
        Adjust(loan, LoanAdjustmentTypes.Withdrawal, 2_000m, new DateOnly(2026, 3, 21));
        var today = new DateOnly(2026, 3, 26);
        LoanAllocator.Recalculate(loan, today, "a");

        // Act
        var ledger = LoanLedgerCalculator.Calculate(loan, today);

        // Assert
        ledger.Periods[1].Status.Should().Be(LoanPeriodStatuses.Paid);
        ledger.Periods[1].AdvanceAdded.Should().Be(3_000m);
        ledger.Periods[2].Status.Should().Be(LoanPeriodStatuses.Overpaid);
    }
}
