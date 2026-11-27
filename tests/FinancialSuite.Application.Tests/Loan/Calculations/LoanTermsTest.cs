using System;
using FluentAssertions;
using JetBrains.Annotations;
using FinancialSuite.Application.Loan.Calculations;
using FinancialSuite.Domain.Constants;
using Xunit;

namespace FinancialSuite.Application.Tests.Loan.Calculations;

[TestSubject(typeof(LoanTerms))]
public class LoanTermsTest
{
    [Fact]
    public void Resolve_MissingTotal_IsAmortizationTimesMonths()
    {
        // Act
        var (terms, error) = LoanTerms.Resolve(null, 30_578m, 5, LoanTermUnits.Years);

        // Assert
        error.Should().BeNull();
        terms!.TotalAmount.Should().Be(1_834_680m);
        terms.TermMonths.Should().Be(60);
        terms.TermUnit.Should().Be(LoanTermUnits.Years);
    }

    [Fact]
    public void Resolve_MissingAmortization_RoundsUpAndLastMonthAbsorbsTheDifference()
    {
        // Act
        var (terms, _) = LoanTerms.Resolve(25_000m, null, 6, LoanTermUnits.Months);

        // Assert
        terms!.MonthlyAmortization.Should().Be(4_166.67m);
        LoanTerms.FinalAmortization(terms.TotalAmount, terms.MonthlyAmortization, terms.TermMonths).Should().Be(4_166.65m);
    }

    [Fact]
    public void Resolve_MissingTerm_IsWholeMonthsRoundedUp()
    {
        // Act
        var (terms, _) = LoanTerms.Resolve(100_000m, 30_000m, null, LoanTermUnits.Years);

        // Assert
        terms!.TermMonths.Should().Be(4);
        terms.TermUnit.Should().Be(LoanTermUnits.Months);
        LoanTerms.FinalAmortization(terms.TotalAmount, terms.MonthlyAmortization, terms.TermMonths).Should().Be(10_000m);
    }

    [Fact]
    public void Resolve_MissingTermThatIsWholeYears_KeepsYears()
    {
        // Act
        var (terms, _) = LoanTerms.Resolve(360_000m, 10_000m, null, LoanTermUnits.Years);

        // Assert
        terms!.TermMonths.Should().Be(36);
        terms.TermUnit.Should().Be(LoanTermUnits.Years);
    }

    [Theory]
    [InlineData(null, null, 12)]
    [InlineData(null, 1000, null)]
    public void Resolve_TwoMissing_ReturnsError(int? total, int? amortization, int? term)
    {
        // Act
        var (terms, error) = LoanTerms.Resolve(total, amortization, term, LoanTermUnits.Months);

        // Assert
        terms.Should().BeNull();
        error.Should().Contain("at least two");
    }

    [Fact]
    public void Resolve_AllThreeInconsistent_ReturnsError()
    {
        // Act
        var (_, error) = LoanTerms.Resolve(50_000m, 10_000m, 12, LoanTermUnits.Months);

        // Assert
        error.Should().Contain("must be more than");
    }

    [Fact]
    public void Resolve_AllThreeConsistentWithSmallerLastMonth_IsAccepted()
    {
        // Act
        var (terms, error) = LoanTerms.Resolve(115_000m, 10_000m, 12, LoanTermUnits.Months);

        // Assert
        error.Should().BeNull();
        LoanTerms.FinalAmortization(terms!.TotalAmount, terms.MonthlyAmortization, terms.TermMonths).Should().Be(5_000m);
    }

    [Theory]
    [InlineData(2026, 1, 10, 25, 1, 2026, 1, 25)]
    [InlineData(2026, 1, 26, 25, 1, 2026, 2, 25)]
    [InlineData(2026, 1, 1, 31, 2, 2026, 2, 28)]
    [InlineData(2026, 1, 1, 31, 3, 2026, 3, 31)]
    [InlineData(2026, 11, 1, 30, 4, 2027, 2, 28)]
    public void DueDate_FirstDueDayOnOrAfterStart_ClampedToMonthEnd(int y, int m, int d, int dueDay, int period, int ey, int em, int ed)
    {
        LoanTerms.DueDate(new DateOnly(y, m, d), dueDay, period).Should().Be(new DateOnly(ey, em, ed));
    }

    [Theory]
    [InlineData(6, 0)]
    [InlineData(11, 0)]
    [InlineData(12, 1)]
    [InlineData(35, 2)]
    [InlineData(60, 5)]
    [InlineData(120, 10)]
    [InlineData(360, 10)]
    public void DurationBracket_IsWholeYearsUnder1AndCappedAt10(int months, int bracket)
    {
        LoanTerms.DurationBracket(months).Should().Be(bracket);
    }

    [Theory]
    [InlineData(36, LoanTermUnits.Years, "3 Years")]
    [InlineData(12, LoanTermUnits.Years, "1 Year")]
    [InlineData(18, LoanTermUnits.Months, "18 Months")]
    [InlineData(24, LoanTermUnits.Months, "24 Months")]
    public void TermDisplay_UsesTheChosenUnit(int months, string unit, string expected)
    {
        LoanTerms.TermDisplay(months, unit).Should().Be(expected);
    }
}
