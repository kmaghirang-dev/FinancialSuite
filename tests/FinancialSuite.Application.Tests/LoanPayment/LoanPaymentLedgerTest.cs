using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using JetBrains.Annotations;
using Microsoft.Extensions.Logging;
using Moq;
using FinancialSuite.Application.LoanPayment;
using FinancialSuite.Application.LoanPayment.Commands.SyncLedger;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Domain.Repositories;
using Xunit;

namespace FinancialSuite.Application.Tests.LoanPayment;

[TestSubject(typeof(LoanPaymentLedger))]
public class LoanPaymentLedgerTest
{
    private static readonly DropDownDetail Cash = new() { DropDownDetailId = Guid.NewGuid(), DisplayValue = "Cash", ForMoneyOut = true };
    private static readonly DropDownDetail GCash = new() { DropDownDetailId = Guid.NewGuid(), DisplayValue = "GCash", ForMoneyOut = true };
    private static readonly DropDownDetail Bank = new() { DropDownDetailId = Guid.NewGuid(), DisplayValue = "Bank Transfer", ForMoneyOut = true };
    private static readonly DropDownDetail Other = new() { DropDownDetailId = Guid.NewGuid(), DisplayValue = "Other", ForMoneyOut = true };
    private static readonly List<DropDownDetail> Methods = [Cash, GCash, Bank, Other];

    private static readonly Domain.Entities.DropDownCategory LoansAndDebt = new()
    {
        DropDownCategoryId = Guid.NewGuid(),
        Value = LoanPaymentLedger.CategoryValue,
        DropDownDetails = [new DropDownDetail { DropDownDetailId = Guid.NewGuid(), Code = LoanPaymentLedger.SubcategoryCode, DisplayValue = "Loan Payment" }]
    };

    private static readonly Domain.Entities.DropDownCategory PaymentMethods = new() { DropDownCategoryId = Guid.NewGuid(), Value = DropDownCategoryValues.PaymentMethod, DropDownDetails = Methods };

    private static (Domain.Entities.Loan, Domain.Entities.LoanPayment) LoanWithPayment(string paymentMethod = "Auto-debit (deposits on the 10th)")
    {
        var loan = new Domain.Entities.Loan { LoanId = Guid.NewGuid(), Name = "My Car Loan", PaymentMethod = paymentMethod };
        var payment = new Domain.Entities.LoanPayment
        {
            LoanPaymentId = Guid.NewGuid(),
            LoanId = loan.LoanId,
            Loan = loan,
            PeriodNumber = 3,
            PaymentDate = new DateOnly(2026, 11, 10),
            Amount = 25_000m,
            ReferenceNumber = "OR-123",
            CreatedBy = "owner@example.com"
        };
        loan.Payments.Add(payment);
        return (loan, payment);
    }

    [Theory]
    [InlineData("GCash", "GCash")]
    [InlineData("pay via gcash app", "GCash")]
    [InlineData("Auto-debit (deposits on the 10th and 25th)", "Bank Transfer")]
    [InlineData("BPI bank", "Bank Transfer")]
    [InlineData("", "Other")]
    [InlineData("Over the counter", "Other")]
    public void PaymentMethodFor_MatchesTheLoansFreeText(string text, string expected)
    {
        LoanPaymentLedger.PaymentMethodFor(text, Methods).Should().Be(Methods.Find(x => x.DisplayValue == expected)!.DropDownDetailId);
    }

    [Fact]
    public async Task Sync_AddsMissingRowsAndUpdatesChangedOnes()
    {
        // Arrange: one payment with no row yet, one whose row is out of date.
        var (loan, missing) = LoanWithPayment();
        var changed = new Domain.Entities.LoanPayment { LoanPaymentId = Guid.NewGuid(), LoanId = loan.LoanId, Loan = loan, PeriodNumber = 4, PaymentDate = new DateOnly(2026, 12, 10), Amount = 25_000m, CreatedBy = "owner@example.com" };
        var staleRow = new Domain.Entities.LedgerTransaction { LoanPaymentId = changed.LoanPaymentId, Amount = 20_000m };

        var repository = new Mock<ILedgerTransactionRepository>();
        repository.Setup(r => r.GetDropDownCategoryByValueAsync(LoanPaymentLedger.CategoryValue)).ReturnsAsync(LoansAndDebt);
        repository.Setup(r => r.GetDropDownCategoryByValueAsync(DropDownCategoryValues.PaymentMethod)).ReturnsAsync(PaymentMethods);
        repository.Setup(r => r.GetLoanPaymentsAsync()).ReturnsAsync([missing, changed]);
        repository.Setup(r => r.GetLoanPaymentRowsAsync()).ReturnsAsync([staleRow]);
        var added = new List<Domain.Entities.LedgerTransaction>();
        repository.Setup(r => r.Add(It.IsAny<Domain.Entities.LedgerTransaction>())).Callback<Domain.Entities.LedgerTransaction>(added.Add);
        var handler = new SyncLoanPaymentLedgerCommandHandler(new Mock<ILogger<SyncLoanPaymentLedgerCommandHandler>>().Object, repository.Object);

        // Act
        var count = await handler.Handle(new SyncLoanPaymentLedgerCommand(), CancellationToken.None);

        // Assert
        count.Should().Be(2);
        added.Should().ContainSingle();
        var row = added[0];
        row.LoanPaymentId.Should().Be(missing.LoanPaymentId);
        row.TransactionType.Should().Be(LedgerTransactionTypes.Expense);
        row.TransactionDate.Should().Be(new DateOnly(2026, 11, 10));
        row.Amount.Should().Be(25_000m);
        row.Description.Should().Be("My Car Loan payment");
        row.Remarks.Should().Be("Month 3 · Ref OR-123");
        row.CategoryId.Should().Be(LoansAndDebt.DropDownCategoryId);
        row.PaymentMethodId.Should().Be(Bank.DropDownDetailId);
        row.CreatedBy.Should().Be("owner@example.com");
        staleRow.Amount.Should().Be(25_000m);
        repository.Verify(r => r.SaveChanges(), Times.Once);
    }

    [Fact]
    public async Task Sync_NothingChanged_DoesNotSave()
    {
        // Arrange
        var (loan, payment) = LoanWithPayment("GCash");
        var lookups = new LoanPaymentLedger.Lookups(LoansAndDebt.DropDownCategoryId, LoansAndDebt.DropDownDetails![0].DropDownDetailId, Methods);
        var row = LoanPaymentLedger.NewRow(payment, loan, lookups, "test");

        var repository = new Mock<ILedgerTransactionRepository>();
        repository.Setup(r => r.GetDropDownCategoryByValueAsync(LoanPaymentLedger.CategoryValue)).ReturnsAsync(LoansAndDebt);
        repository.Setup(r => r.GetDropDownCategoryByValueAsync(DropDownCategoryValues.PaymentMethod)).ReturnsAsync(PaymentMethods);
        repository.Setup(r => r.GetLoanPaymentsAsync()).ReturnsAsync([payment]);
        repository.Setup(r => r.GetLoanPaymentRowsAsync()).ReturnsAsync([row]);
        var handler = new SyncLoanPaymentLedgerCommandHandler(new Mock<ILogger<SyncLoanPaymentLedgerCommandHandler>>().Object, repository.Object);

        // Act
        var count = await handler.Handle(new SyncLoanPaymentLedgerCommand(), CancellationToken.None);

        // Assert
        count.Should().Be(0);
        repository.Verify(r => r.SaveChanges(), Times.Never);
    }
}
