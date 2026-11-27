using System;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Entities;

namespace FinancialSuite.Application.Tests.Loan;

internal static class LoanTestData
{
    // 10,000 a month for 6 months (60,000), due on the 25th starting Jan 2026.
    public static Domain.Entities.Loan NewLoan(bool autoDeduct, decimal amortization = 10_000m, int termMonths = 6, decimal? total = null)
        => new()
        {
            LoanId = Guid.NewGuid(),
            Name = "Car Loan",
            LoanType = new DropDownDetail { DropDownDetailId = Guid.NewGuid(), DisplayValue = autoDeduct ? "Auto-Debit Loan" : "Personal Loan", SupportsAutoDeduction = autoDeduct },
            TotalAmount = total ?? amortization * termMonths,
            MonthlyAmortization = amortization,
            TermMonths = termMonths,
            TermUnit = LoanTermUnits.Months,
            StartDate = new DateOnly(2026, 1, 1),
            PaymentDueDay = 25,
            Status = LoanStatuses.Active,
            CreatedBy = "user@example.com",
            IsActive = true
        };

    public static Domain.Entities.LoanAdvanceAdjustment Adjust(Domain.Entities.Loan loan, string type, decimal amount, DateOnly date)
    {
        var adjustment = new Domain.Entities.LoanAdvanceAdjustment { LoanAdvanceAdjustmentId = Guid.NewGuid(), LoanId = loan.LoanId, Type = type, Amount = amount, AdjustmentDate = date };
        loan.AdvanceAdjustments.Add(adjustment);
        return adjustment;
    }

    public static Domain.Entities.LoanPayment Pay(Domain.Entities.Loan loan, int period, decimal amount, DateOnly date)
    {
        var payment = new Domain.Entities.LoanPayment
        {
            LoanPaymentId = Guid.NewGuid(),
            LoanId = loan.LoanId,
            PeriodNumber = period,
            PaymentDate = date,
            Amount = amount,
            DateCreated = date.ToDateTime(TimeOnly.MinValue).AddMinutes(loan.Payments.Count)
        };
        loan.Payments.Add(payment);
        return payment;
    }
}
