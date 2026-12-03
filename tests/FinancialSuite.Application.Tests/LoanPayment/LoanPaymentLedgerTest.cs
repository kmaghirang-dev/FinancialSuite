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

    // Money Out › Loans & Debt › Loan Payment.
    private static readonly List<DropDownDetail> Tree = BuildTree();
    private static readonly DropDownDetail LoanPaymentNode = Tree[2];

    private static List<DropDownDetail> BuildTree()
    {
        var moneyOut = new DropDownDetail { DropDownDetailId = Guid.NewGuid(), Code = TransactionTypeCodes.MoneyOut, DisplayValue = "Money Out" };
        var loans = new DropDownDetail { DropDownDetailId = Guid.NewGuid(), Code = LoanPaymentLedger.CategoryCode, DisplayValue = "Loans & Debt", ParentDropDownDetail = moneyOut, ParentDropDownDetailId = moneyOut.DropDownDetailId };
        var payment = new DropDownDetail { DropDownDetailId = Guid.NewGuid(), Code = LoanPaymentLedger.SubcategoryCode, DisplayValue = "Loan Payment", ParentDropDownDetail = loans, ParentDropDownDetailId = loans.DropDownDetailId };
        moneyOut.ChildDropDownDetails.Add(loans);
        loans.ChildDropDownDetails.Add(payment);
        return [moneyOut, loans, payment];
    }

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
        repository.Setup(r => r.GetCategoryTreeAsync()).ReturnsAsync(Tree);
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
        row.TransactionCategoryId.Should().Be(LoanPaymentNode.DropDownDetailId);
        row.PaymentMethodId.Should().Be(Bank.DropDownDetailId);
        row.CreatedBy.Should().Be("owner@example.com");
        staleRow.Amount.Should().Be(25_000m);
        repository.Verify(r => r.SaveChanges(), Times.Once);
    }

    [Fact]
    public async Task Sync_PaymentBeforeLedgerStart_GetsNoRowAndLosesAnExistingOne()
    {
        // Arrange: two September payments, one already mirrored.
        var (loan, unmirrored) = LoanWithPayment();
        unmirrored.PaymentDate = new DateOnly(2026, 9, 10);
        var mirrored = new Domain.Entities.LoanPayment { LoanPaymentId = Guid.NewGuid(), LoanId = loan.LoanId, Loan = loan, PeriodNumber = 2, PaymentDate = new DateOnly(2026, 9, 30), Amount = 25_000m, CreatedBy = "owner@example.com" };
        var earlyRow = new Domain.Entities.LedgerTransaction { LoanPaymentId = mirrored.LoanPaymentId, Amount = 25_000m };

        var repository = new Mock<ILedgerTransactionRepository>();
        repository.Setup(r => r.GetCategoryTreeAsync()).ReturnsAsync(Tree);
        repository.Setup(r => r.GetDropDownCategoryByValueAsync(DropDownCategoryValues.PaymentMethod)).ReturnsAsync(PaymentMethods);
        repository.Setup(r => r.GetLoanPaymentsAsync()).ReturnsAsync([unmirrored, mirrored]);
        repository.Setup(r => r.GetLoanPaymentRowsAsync()).ReturnsAsync([earlyRow]);
        var handler = new SyncLoanPaymentLedgerCommandHandler(new Mock<ILogger<SyncLoanPaymentLedgerCommandHandler>>().Object, repository.Object);

        // Act
        var count = await handler.Handle(new SyncLoanPaymentLedgerCommand(), CancellationToken.None);

        // Assert
        count.Should().Be(1);
        repository.Verify(r => r.Add(It.IsAny<Domain.Entities.LedgerTransaction>()), Times.Never);
        repository.Verify(r => r.Remove(earlyRow), Times.Once);
        repository.Verify(r => r.SaveChanges(), Times.Once);
    }

    [Fact]
    public async Task SyncAsync_PaymentMovedBeforeLedgerStart_RemovesItsRow()
    {
        // Arrange
        var (loan, payment) = LoanWithPayment();
        payment.PaymentDate = new DateOnly(2026, 9, 25);
        var row = new Domain.Entities.LedgerTransaction { LoanPaymentId = payment.LoanPaymentId };
        var repository = new Mock<ILedgerTransactionRepository>();
        repository.Setup(r => r.GetByLoanPaymentIdAsync(payment.LoanPaymentId)).ReturnsAsync(row);

        // Act
        await LoanPaymentLedger.SyncAsync(repository.Object, payment, loan, "test");

        // Assert
        repository.Verify(r => r.Remove(row), Times.Once);
        repository.Verify(r => r.Add(It.IsAny<Domain.Entities.LedgerTransaction>()), Times.Never);
    }

    [Fact]
    public async Task Sync_NothingChanged_DoesNotSave()
    {
        // Arrange
        var (loan, payment) = LoanWithPayment("GCash");
        var lookups = new LoanPaymentLedger.Lookups(LoanPaymentNode.DropDownDetailId, Methods);
        var row = LoanPaymentLedger.NewRow(payment, loan, lookups, "test");

        var repository = new Mock<ILedgerTransactionRepository>();
        repository.Setup(r => r.GetCategoryTreeAsync()).ReturnsAsync(Tree);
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
