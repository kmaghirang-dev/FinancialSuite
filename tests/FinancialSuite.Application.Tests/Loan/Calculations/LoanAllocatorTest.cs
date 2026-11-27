using System;
using System.Linq;
using FluentAssertions;
using JetBrains.Annotations;
using FinancialSuite.Application.Loan.Calculations;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Domain.Exceptions;
using Xunit;
using static FinancialSuite.Application.Tests.Loan.LoanTestData;

namespace FinancialSuite.Application.Tests.Loan.Calculations;

[TestSubject(typeof(LoanAllocator))]
public class LoanAllocatorTest
{
    private static readonly DateOnly Mar31 = new(2026, 3, 31);

    [Fact]
    public void Allocate_Overpayment_KeepsAmountAndSplitsAppliedAndAdvance()
    {
        // Arrange
        var loan = NewLoan(autoDeduct: true);
        var payment = Pay(loan, 1, 20_000m, new DateOnly(2026, 1, 20));

        // Act
        LoanAllocator.Allocate(loan);

        // Assert
        payment.Amount.Should().Be(20_000m);
        payment.AppliedAmount.Should().Be(10_000m);
        payment.AdvanceAmount.Should().Be(10_000m);
    }

    [Fact]
    public void Recalculate_AutoDeduct_AdvanceCoversTheNextDueMonthOnItsDueDate()
    {
        // Arrange: Jan 20,000 cash, Feb nothing, Mar 10,000 cash.
        var loan = NewLoan(autoDeduct: true);
        Pay(loan, 1, 20_000m, new DateOnly(2026, 1, 20));
        Pay(loan, 3, 10_000m, new DateOnly(2026, 3, 20));

        // Act
        var created = LoanAllocator.Recalculate(loan, Mar31, "user@example.com");

        // Assert
        created.Should().ContainSingle();
        created[0].PeriodNumber.Should().Be(2);
        created[0].Amount.Should().Be(10_000m);
        created[0].DeductionDate.Should().Be(new DateOnly(2026, 2, 25));
        created[0].CreatedBy.Should().Be(loan.CreatedBy);
        LoanAllocator.RemainingBalance(loan).Should().Be(30_000m);
    }

    [Fact]
    public void Recalculate_RunTwice_DoesNotDeductTwice()
    {
        // Arrange
        var loan = NewLoan(autoDeduct: true);
        Pay(loan, 1, 30_000m, new DateOnly(2026, 1, 20));

        // Act
        var first = LoanAllocator.Recalculate(loan, Mar31, "a");
        var second = LoanAllocator.Recalculate(loan, Mar31, "a");

        // Assert
        first.Select(x => x.PeriodNumber).Should().Equal(2, 3);
        second.Should().BeEmpty();
        loan.AdvanceDeductions.Sum(x => x.Amount).Should().Be(20_000m);
    }

    [Fact]
    public void Recalculate_FutureMonths_AreNotCoveredBeforeTheyAreDue()
    {
        // Arrange
        var loan = NewLoan(autoDeduct: true);
        Pay(loan, 1, 60_000m, new DateOnly(2026, 1, 20));

        // Act
        var created = LoanAllocator.Recalculate(loan, new DateOnly(2026, 2, 24), "a");

        // Assert
        created.Should().BeEmpty();
    }

    [Fact]
    public void Recalculate_Underpayment_IsToppedUpWithPartialAdvance()
    {
        // Arrange: 4,000 advance from January; February only 3,000 cash.
        var loan = NewLoan(autoDeduct: true);
        Pay(loan, 1, 14_000m, new DateOnly(2026, 1, 20));
        Pay(loan, 2, 3_000m, new DateOnly(2026, 2, 20));

        // Act
        var created = LoanAllocator.Recalculate(loan, new DateOnly(2026, 2, 28), "a");

        // Assert
        created.Should().ContainSingle().Which.Amount.Should().Be(4_000m);
        LoanAllocator.RemainingBalance(loan).Should().Be(60_000m - 10_000m - 3_000m - 4_000m);
    }

    [Fact]
    public void Recalculate_CombinesAdvanceFromSeveralPayments()
    {
        // Arrange
        var loan = NewLoan(autoDeduct: true);
        Pay(loan, 1, 13_000m, new DateOnly(2026, 1, 20));
        Pay(loan, 2, 18_000m, new DateOnly(2026, 2, 20));

        // Act: March needs 10,000: 3,000 left from January plus 7,000 of February's 8,000.
        var created = LoanAllocator.Recalculate(loan, Mar31, "a");

        // Assert
        created.Should().ContainSingle().Which.Amount.Should().Be(10_000m);
        LoanAllocator.AdvanceBalance(loan).Should().Be(1_000m);
    }

    [Fact]
    public void Recalculate_ManualType_KeepsAdvanceWithoutApplyingIt()
    {
        // Arrange
        var loan = NewLoan(autoDeduct: false);
        Pay(loan, 1, 20_000m, new DateOnly(2026, 1, 20));

        // Act
        var created = LoanAllocator.Recalculate(loan, Mar31, "a");

        // Assert
        created.Should().BeEmpty();
        loan.Payments[0].AdvanceAmount.Should().Be(10_000m);
    }

    [Fact]
    public void Recalculate_ManualTypeForced_AppliesAdvance()
    {
        // Arrange
        var loan = NewLoan(autoDeduct: false);
        Pay(loan, 1, 20_000m, new DateOnly(2026, 1, 20));

        // Act
        var created = LoanAllocator.Recalculate(loan, Mar31, "a", forceApplyAdvance: true);

        // Assert
        created.Should().ContainSingle().Which.PeriodNumber.Should().Be(2);
    }

    [Fact]
    public void Recalculate_ReversedMonth_IsNotDeductedAgainAutomatically()
    {
        // Arrange
        var loan = NewLoan(autoDeduct: true);
        Pay(loan, 1, 20_000m, new DateOnly(2026, 1, 20));
        loan.AdvanceDeductions.Add(new Domain.Entities.LoanAdvanceDeduction { LoanAdvanceDeductionId = Guid.NewGuid(), LoanId = loan.LoanId, PeriodNumber = 2, Amount = 10_000m, IsReversed = true });

        // Act
        var created = LoanAllocator.Recalculate(loan, Mar31, "a");

        // Assert: February is skipped; March gets the advance instead.
        created.Should().ContainSingle().Which.PeriodNumber.Should().Be(3);
    }

    [Fact]
    public void Allocate_PaymentReducedBelowItsUsedAdvance_ThrowsConflict()
    {
        // Arrange
        var loan = NewLoan(autoDeduct: true);
        var january = Pay(loan, 1, 20_000m, new DateOnly(2026, 1, 20));
        LoanAllocator.Recalculate(loan, Mar31, "a");
        january.Amount = 15_000m;

        // Act
        var act = () => LoanAllocator.Allocate(loan);

        // Assert
        act.Should().Throw<ConflictException>().WithMessage("*more was withdrawn or used*");
    }

    [Fact]
    public void Allocate_CashForAMonthAlreadyCoveredByAdvance_BecomesAdvance()
    {
        // Arrange
        var loan = NewLoan(autoDeduct: true);
        Pay(loan, 1, 20_000m, new DateOnly(2026, 1, 20));
        LoanAllocator.Recalculate(loan, Mar31, "a");
        var late = Pay(loan, 2, 10_000m, new DateOnly(2026, 3, 1));

        // Act
        LoanAllocator.Allocate(loan);

        // Assert
        late.AppliedAmount.Should().Be(0m);
        late.AdvanceAmount.Should().Be(10_000m);
    }

    [Fact]
    public void Allocate_PaymentOutsideTheTerm_ThrowsConflict()
    {
        // Arrange
        var loan = NewLoan(autoDeduct: true);
        Pay(loan, 7, 10_000m, new DateOnly(2026, 1, 20));

        // Act
        var act = () => LoanAllocator.Allocate(loan);

        // Assert
        act.Should().Throw<ConflictException>().WithMessage("*outside the 6-month term*");
    }

    [Fact]
    public void Recalculate_EverythingCovered_SetsFullyPaid_AndInactiveIsKept()
    {
        // Arrange
        var loan = NewLoan(autoDeduct: false, termMonths: 2);
        Pay(loan, 1, 10_000m, new DateOnly(2026, 1, 20));
        Pay(loan, 2, 10_000m, new DateOnly(2026, 1, 20));

        // Act
        LoanAllocator.Recalculate(loan, Mar31, "a");
        var fullyPaid = loan.Status;
        loan.Status = LoanStatuses.Inactive;
        LoanAllocator.Recalculate(loan, Mar31, "a");

        // Assert
        fullyPaid.Should().Be(LoanStatuses.FullyPaid);
        loan.Status.Should().Be(LoanStatuses.Inactive);
    }

    [Fact]
    public void Recalculate_FinalMonth_RequiresOnlyTheSmallerFinalAmount()
    {
        // Arrange: 25,000 over 6 months = 4,166.67 x 5 + 4,166.65.
        var loan = NewLoan(autoDeduct: false, amortization: 4_166.67m, total: 25_000m);
        var last = Pay(loan, 6, 4_166.67m, new DateOnly(2026, 1, 20));

        // Act
        LoanAllocator.Allocate(loan);

        // Assert
        last.AppliedAmount.Should().Be(4_166.65m);
        last.AdvanceAmount.Should().Be(0.02m);
    }

    [Fact]
    public void Allocate_WithdrawalMoreThanTheAdvanceOnItsDate_ThrowsConflict()
    {
        // Arrange: 10,000 advance on Jan 20, 12,000 withdrawn on Jan 21.
        var loan = NewLoan(autoDeduct: true);
        Pay(loan, 1, 20_000m, new DateOnly(2026, 1, 20));
        Adjust(loan, LoanAdjustmentTypes.Withdrawal, 12_000m, new DateOnly(2026, 1, 21));

        // Act
        var act = () => LoanAllocator.Allocate(loan);

        // Assert
        act.Should().Throw<ConflictException>().WithMessage("*Jan 21, 2026*");
    }

    [Fact]
    public void Allocate_WithdrawalCoveredByADepositTheSameDay_IsAllowed()
    {
        // Arrange
        var loan = NewLoan(autoDeduct: true);
        Pay(loan, 1, 12_000m, new DateOnly(2026, 1, 20));
        Adjust(loan, LoanAdjustmentTypes.Withdrawal, 5_000m, new DateOnly(2026, 1, 21));
        Adjust(loan, LoanAdjustmentTypes.Deposit, 4_000m, new DateOnly(2026, 1, 21));

        // Act
        LoanAllocator.Allocate(loan);

        // Assert
        LoanAllocator.AdvanceBalance(loan).Should().Be(1_000m);
    }

    [Fact]
    public void Recalculate_AdvanceNeededByALaterWithdrawal_IsNotUsed()
    {
        // Arrange: 15,000 advance in January; 8,000 of it is withdrawn in March, so February can only take 7,000.
        var loan = NewLoan(autoDeduct: true);
        Pay(loan, 1, 25_000m, new DateOnly(2026, 1, 20));
        Adjust(loan, LoanAdjustmentTypes.Withdrawal, 8_000m, new DateOnly(2026, 3, 1));

        // Act
        var created = LoanAllocator.Recalculate(loan, new DateOnly(2026, 3, 2), "a");

        // Assert
        created.Should().ContainSingle().Which.Amount.Should().Be(7_000m);
        LoanAllocator.AdvanceBalance(loan).Should().Be(0m);
    }

    [Fact]
    public void Recalculate_LateDeposit_CoversAShortMonthOnTheDepositDate()
    {
        // Arrange: February is due with nothing paid; 10,000 is deposited to the advance on Mar 5.
        var loan = NewLoan(autoDeduct: true);
        Pay(loan, 1, 10_000m, new DateOnly(2026, 1, 20));
        Adjust(loan, LoanAdjustmentTypes.Deposit, 10_000m, new DateOnly(2026, 3, 5));

        // Act
        var created = LoanAllocator.Recalculate(loan, new DateOnly(2026, 3, 6), "a");

        // Assert
        created.Should().ContainSingle();
        created[0].PeriodNumber.Should().Be(2);
        created[0].DeductionDate.Should().Be(new DateOnly(2026, 3, 5));
    }
}
