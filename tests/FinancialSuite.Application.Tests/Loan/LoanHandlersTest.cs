using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using FluentAssertions;
using FluentValidation.TestHelper;
using JetBrains.Annotations;
using Microsoft.Extensions.Logging;
using Moq;
using FinancialSuite.Application.Loan.Calculations;
using FinancialSuite.Application.Loan.Commands.ApplyAdvance;
using FinancialSuite.Application.Loan.Commands.Create;
using FinancialSuite.Application.Loan.Commands.Update;
using FinancialSuite.Application.Loan.Dtos;
using FinancialSuite.Application.Loan.Queries.GetById;
using FinancialSuite.Application.Loan.Queries.GetOverview;
using FinancialSuite.Application.LoanAdvanceAdjustment.Commands.Create;
using FinancialSuite.Application.LoanAdvanceAdjustment.Dtos;
using FinancialSuite.Application.LoanAdvanceDeduction.Commands.Reverse;
using FinancialSuite.Application.LoanPayment.Commands.Create;
using FinancialSuite.Application.LoanPayment.Commands.Delete;
using FinancialSuite.Application.LoanPayment.Commands.Update;
using FinancialSuite.Application.LoanPayment.Dtos;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;
using Xunit;
using static FinancialSuite.Application.Tests.Loan.LoanTestData;

namespace FinancialSuite.Application.Tests.Loan;

[TestSubject(typeof(CreateLoanPaymentCommandHandler))]
public class LoanHandlersTest
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.Today);

    private readonly Mock<ILoanRepository> _repositoryMock = new();
    private readonly Mock<ILedgerTransactionRepository> _ledgerRepositoryMock = new();
    private readonly IMapper _mapper = new MapperConfiguration(cfg =>
    {
        cfg.AddProfile<LoanProfile>();
        cfg.AddProfile<LoanPaymentProfile>();
        cfg.AddProfile<LoanAdvanceAdjustmentProfile>();
    }).CreateMapper();
    private readonly Mock<IUserContext> _userContextMock = new();
    private readonly List<Domain.Entities.LoanAdvanceDeduction> _addedDeductions = [];
    private readonly Domain.Entities.Loan _loan;

    public LoanHandlersTest()
    {
        _userContextMock.Setup(uc => uc.GetCurrentUser()).Returns(new CurrentUser("1", "user@example.com", [], null));

        // Auto-debit, 10,000 x 6, due on the 1st: months 1 and 2 (the 1st of last month and of this month) are due.
        _loan = NewLoan(autoDeduct: true);
        _loan.StartDate = new DateOnly(Today.Year, Today.Month, 1).AddMonths(-1);
        _loan.PaymentDueDay = 1;

        _repositoryMock.Setup(repo => repo.GetWithHistoryAsync(_loan.LoanId)).ReturnsAsync(_loan);
        _repositoryMock.Setup(repo => repo.InLoanTransactionAsync(It.IsAny<Guid>(), It.IsAny<Func<Task<Guid>>>())).Returns((Guid _, Func<Task<Guid>> work) => work());
        _repositoryMock.Setup(repo => repo.InLoanTransactionAsync(It.IsAny<Guid>(), It.IsAny<Func<Task<int>>>())).Returns((Guid _, Func<Task<int>> work) => work());
        _repositoryMock.Setup(repo => repo.InLoanTransactionAsync(It.IsAny<Guid>(), It.IsAny<Func<Task>>())).Returns((Guid _, Func<Task> work) => work());
        _repositoryMock.Setup(repo => repo.AddAdvanceDeduction(It.IsAny<Domain.Entities.LoanAdvanceDeduction>())).Callback<Domain.Entities.LoanAdvanceDeduction>(_addedDeductions.Add);
    }

    private void SetUpLoanType(bool autoDeduct, string category = DropDownCategoryValues.LoanType)
    {
        _repositoryMock.Setup(repo => repo.GetLoanTypeAsync(It.IsAny<Guid>()))
            .ReturnsAsync((Guid id) => new DropDownDetail { DropDownDetailId = id, SupportsAutoDeduction = autoDeduct, DropDownCategory = new Domain.Entities.DropDownCategory { Value = category } });
    }

    [Fact]
    public async Task CreateLoan_WithoutTotal_CalculatesItAndStartsActive()
    {
        // Arrange
        SetUpLoanType(true);
        Domain.Entities.Loan created = null;
        _repositoryMock.Setup(repo => repo.CreateAsync(It.IsAny<Domain.Entities.Loan>()))
            .Callback<Domain.Entities.Loan>(loan => created = loan)
            .ReturnsAsync(Guid.NewGuid());
        var handler = new CreateLoanCommandHandler(new Mock<ILogger<CreateLoanCommandHandler>>().Object, _mapper, _userContextMock.Object, _repositoryMock.Object);

        // Act
        await handler.Handle(new CreateLoanCommand
        {
            Name = " Car Loan ", LoanTypeId = Guid.NewGuid(), MonthlyAmortization = 30_578m, TermValue = 5, TermUnit = LoanTermUnits.Years,
            StartDate = new DateOnly(2025, 10, 1), PaymentDueDay = 25
        }, CancellationToken.None);

        // Assert
        created!.Name.Should().Be("Car Loan");
        created.TotalAmount.Should().Be(1_834_680m);
        created.TermMonths.Should().Be(60);
        created.TermUnit.Should().Be(LoanTermUnits.Years);
        created.Status.Should().Be(LoanStatuses.Active);
        created.IsActive.Should().BeTrue();
        created.CreatedBy.Should().Be("user@example.com");
    }

    [Fact]
    public async Task CreateLoan_TypeFromAnotherCategory_ThrowsNotFound()
    {
        // Arrange
        SetUpLoanType(true, DropDownCategoryValues.PaymentMethod);
        var handler = new CreateLoanCommandHandler(new Mock<ILogger<CreateLoanCommandHandler>>().Object, _mapper, _userContextMock.Object, _repositoryMock.Object);

        // Act
        Func<Task> act = () => handler.Handle(new CreateLoanCommand { Name = "X", LoanTypeId = Guid.NewGuid(), TotalAmount = 1000m, TermValue = 2, TermUnit = LoanTermUnits.Months, StartDate = Today, PaymentDueDay = 1 }, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public void CreateLoanValidator_TwoOfThreeMissing_Fails()
    {
        // Act
        var result = new CreateLoanCommandValidator().TestValidate(new CreateLoanCommand { Name = "X", LoanTypeId = Guid.NewGuid(), TotalAmount = 1000m, TermUnit = LoanTermUnits.Months, StartDate = Today, PaymentDueDay = 1 });

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.TotalAmount).WithErrorMessage("Enter at least two of total amount, monthly amortization and term.");
    }

    [Fact]
    public async Task CreatePayment_Overpayment_IsSplitAndAppliedToDueMonths()
    {
        // Arrange: 25,000 paid without choosing a month goes to month 1; the excess then covers month 2.
        var handler = new CreateLoanPaymentCommandHandler(new Mock<ILogger<CreateLoanPaymentCommandHandler>>().Object, _mapper, _userContextMock.Object, _repositoryMock.Object, _ledgerRepositoryMock.Object);

        // Act
        var id = await handler.Handle(new CreateLoanPaymentCommand { LoanId = _loan.LoanId, PaymentDate = Today, Amount = 25_000m, ReferenceNumber = " R1 " }, CancellationToken.None);

        // Assert
        var payment = _loan.Payments.Single();
        payment.LoanPaymentId.Should().Be(id);
        payment.PeriodNumber.Should().Be(1);
        payment.AppliedAmount.Should().Be(10_000m);
        payment.AdvanceAmount.Should().Be(15_000m);
        payment.ReferenceNumber.Should().Be("R1");
        _addedDeductions.Should().ContainSingle(x => x.PeriodNumber == 2 && x.Amount == 10_000m);
        _repositoryMock.Verify(repo => repo.AddPayment(payment), Times.Once);
        _repositoryMock.Verify(repo => repo.SaveChanges(), Times.Once);
    }

    [Fact]
    public async Task CreatePayment_ForUnderpaidDueMonth_TopsUpFromAdvance()
    {
        // Arrange: 12,000 for month 1 leaves 2,000 advance, so a payment without a month goes to month 2.
        Pay(_loan, 1, 12_000m, Today.AddDays(-40));
        LoanAllocator.Allocate(_loan);
        var handler = new CreateLoanPaymentCommandHandler(new Mock<ILogger<CreateLoanPaymentCommandHandler>>().Object, _mapper, _userContextMock.Object, _repositoryMock.Object, _ledgerRepositoryMock.Object);

        // Act
        await handler.Handle(new CreateLoanPaymentCommand { LoanId = _loan.LoanId, PaymentDate = Today, Amount = 8_000m }, CancellationToken.None);

        // Assert
        _loan.Payments.Last().PeriodNumber.Should().Be(2);
        _addedDeductions.Should().ContainSingle(x => x.PeriodNumber == 2 && x.Amount == 2_000m);
    }

    [Fact]
    public async Task CreatePayment_ArchivedLoan_ThrowsConflict()
    {
        // Arrange
        _loan.IsActive = false;
        var handler = new CreateLoanPaymentCommandHandler(new Mock<ILogger<CreateLoanPaymentCommandHandler>>().Object, _mapper, _userContextMock.Object, _repositoryMock.Object, _ledgerRepositoryMock.Object);

        // Act
        Func<Task> act = () => handler.Handle(new CreateLoanPaymentCommand { LoanId = _loan.LoanId, PaymentDate = Today, Amount = 1m }, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task CreatePayment_MonthOutsideTheTerm_ThrowsConflictAndDoesNotSave()
    {
        // Arrange
        var handler = new CreateLoanPaymentCommandHandler(new Mock<ILogger<CreateLoanPaymentCommandHandler>>().Object, _mapper, _userContextMock.Object, _repositoryMock.Object, _ledgerRepositoryMock.Object);

        // Act
        Func<Task> act = () => handler.Handle(new CreateLoanPaymentCommand { LoanId = _loan.LoanId, PeriodNumber = 7, PaymentDate = Today, Amount = 1m }, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
        _repositoryMock.Verify(repo => repo.SaveChanges(), Times.Never);
    }

    [Fact]
    public async Task UpdatePayment_BelowItsUsedAdvance_ThrowsConflict()
    {
        // Arrange: month 1 overpaid by 10,000, which already covered month 2.
        var payment = Pay(_loan, 1, 20_000m, Today.AddDays(-40));
        _loan.AdvanceDeductions.Add(new Domain.Entities.LoanAdvanceDeduction { LoanAdvanceDeductionId = Guid.NewGuid(), LoanId = _loan.LoanId, PeriodNumber = 2, Amount = 10_000m, DeductionDate = LoanTerms.DueDate(_loan, 2) });
        _repositoryMock.Setup(repo => repo.GetPaymentAsync(payment.LoanPaymentId)).ReturnsAsync(payment);
        var handler = new UpdateLoanPaymentCommandHandler(new Mock<ILogger<UpdateLoanPaymentCommandHandler>>().Object, _mapper, _userContextMock.Object, _repositoryMock.Object, _ledgerRepositoryMock.Object);

        // Act
        Func<Task> act = () => handler.Handle(new UpdateLoanPaymentCommand { LoanPaymentId = payment.LoanPaymentId, PeriodNumber = 1, PaymentDate = payment.PaymentDate, Amount = 15_000m }, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>().WithMessage("*more was withdrawn or used*");
        _repositoryMock.Verify(repo => repo.SaveChanges(), Times.Never);
    }

    [Fact]
    public async Task DeletePayment_WithActiveAdvanceUse_ThrowsConflict()
    {
        // Arrange
        var payment = Pay(_loan, 1, 20_000m, Today.AddDays(-40));
        _loan.AdvanceDeductions.Add(new Domain.Entities.LoanAdvanceDeduction { LoanAdvanceDeductionId = Guid.NewGuid(), LoanId = _loan.LoanId, PeriodNumber = 2, Amount = 10_000m, DeductionDate = LoanTerms.DueDate(_loan, 2) });
        _repositoryMock.Setup(repo => repo.GetPaymentAsync(payment.LoanPaymentId)).ReturnsAsync(payment);
        var handler = new DeleteLoanPaymentCommandHandler(new Mock<ILogger<DeleteLoanPaymentCommandHandler>>().Object, _userContextMock.Object, _repositoryMock.Object, _ledgerRepositoryMock.Object);

        // Act
        Func<Task> act = () => handler.Handle(new DeleteLoanPaymentCommand(payment.LoanPaymentId), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>().WithMessage("*more was withdrawn or used*");
        _repositoryMock.Verify(repo => repo.SaveChanges(), Times.Never);
    }

    [Fact]
    public async Task DeletePayment_WithOnlyReversedUse_IsAllowedAndKeepsTheHistory()
    {
        // Arrange
        var payment = Pay(_loan, 1, 20_000m, Today.AddDays(-40));
        var reversed = new Domain.Entities.LoanAdvanceDeduction { LoanAdvanceDeductionId = Guid.NewGuid(), LoanId = _loan.LoanId, PeriodNumber = 2, Amount = 10_000m, IsReversed = true };
        _loan.AdvanceDeductions.Add(reversed);
        _repositoryMock.Setup(repo => repo.GetPaymentAsync(payment.LoanPaymentId)).ReturnsAsync(payment);
        var handler = new DeleteLoanPaymentCommandHandler(new Mock<ILogger<DeleteLoanPaymentCommandHandler>>().Object, _userContextMock.Object, _repositoryMock.Object, _ledgerRepositoryMock.Object);

        // Act
        await handler.Handle(new DeleteLoanPaymentCommand(payment.LoanPaymentId), CancellationToken.None);

        // Assert
        _loan.Payments.Should().BeEmpty();
        _loan.AdvanceDeductions.Should().Contain(reversed);
        _repositoryMock.Verify(repo => repo.RemovePayment(payment), Times.Once);
        _repositoryMock.Verify(repo => repo.SaveChanges(), Times.Once);
    }

    [Fact]
    public async Task ReverseDeduction_KeepsTheRowAndReturnsTheAdvance()
    {
        // Arrange
        var payment = Pay(_loan, 1, 20_000m, Today.AddDays(-40));
        var deduction = new Domain.Entities.LoanAdvanceDeduction { LoanAdvanceDeductionId = Guid.NewGuid(), LoanId = _loan.LoanId, PeriodNumber = 2, Amount = 10_000m, DeductionDate = LoanTerms.DueDate(_loan, 2) };
        _loan.AdvanceDeductions.Add(deduction);
        _repositoryMock.Setup(repo => repo.GetAdvanceDeductionAsync(deduction.LoanAdvanceDeductionId)).ReturnsAsync(deduction);
        var handler = new ReverseLoanAdvanceDeductionCommandHandler(new Mock<ILogger<ReverseLoanAdvanceDeductionCommandHandler>>().Object, _userContextMock.Object, _repositoryMock.Object);

        // Act
        await handler.Handle(new ReverseLoanAdvanceDeductionCommand { LoanAdvanceDeductionId = deduction.LoanAdvanceDeductionId, Reason = " Paid in cash " }, CancellationToken.None);

        // Assert
        deduction.IsReversed.Should().BeTrue();
        deduction.ReversalReason.Should().Be("Paid in cash");
        deduction.ReversedDate.Should().NotBeNull();
        _loan.AdvanceDeductions.Should().Contain(deduction);
        _addedDeductions.Should().BeEmpty("month 2 was reversed, so the automatic run leaves it alone");
    }

    [Fact]
    public async Task ReverseDeduction_AlreadyReversed_ThrowsConflict()
    {
        // Arrange
        var payment = Pay(_loan, 1, 20_000m, Today.AddDays(-40));
        var deduction = new Domain.Entities.LoanAdvanceDeduction { LoanAdvanceDeductionId = Guid.NewGuid(), LoanId = _loan.LoanId, PeriodNumber = 1, Amount = 1m, IsReversed = true };
        _loan.AdvanceDeductions.Add(deduction);
        _repositoryMock.Setup(repo => repo.GetAdvanceDeductionAsync(deduction.LoanAdvanceDeductionId)).ReturnsAsync(deduction);
        var handler = new ReverseLoanAdvanceDeductionCommandHandler(new Mock<ILogger<ReverseLoanAdvanceDeductionCommandHandler>>().Object, _userContextMock.Object, _repositoryMock.Object);

        // Act
        Func<Task> act = () => handler.Handle(new ReverseLoanAdvanceDeductionCommand { LoanAdvanceDeductionId = deduction.LoanAdvanceDeductionId }, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task ApplyAdvance_ManualType_UsesAdvanceOnDueMonths()
    {
        // Arrange: month 2 due and unpaid, 10,000 advance from month 1.
        _loan.LoanType!.SupportsAutoDeduction = false;
        _loan.StartDate = _loan.StartDate.AddMonths(-1);
        Pay(_loan, 1, 20_000m, Today.AddDays(-40));
        var handler = new ApplyLoanAdvanceCommandHandler(new Mock<ILogger<ApplyLoanAdvanceCommandHandler>>().Object, _userContextMock.Object, _repositoryMock.Object);

        // Act
        var count = await handler.Handle(new ApplyLoanAdvanceCommand(_loan.LoanId), CancellationToken.None);

        // Assert
        count.Should().Be(1);
        _addedDeductions.Should().ContainSingle(x => x.PeriodNumber == 2 && x.Amount == 10_000m);
    }

    [Fact]
    public async Task UpdateLoan_InactiveIsKept_OtherStatusesFollowTheBalance()
    {
        // Arrange
        SetUpLoanType(true);
        var handler = new UpdateLoanCommandHandler(new Mock<ILogger<UpdateLoanCommandHandler>>().Object, _mapper, _userContextMock.Object, _repositoryMock.Object);
        UpdateLoanCommand Command(string status) => new()
        {
            LoanId = _loan.LoanId, Name = "Car", LoanTypeId = _loan.LoanTypeId, MonthlyAmortization = 10_000m, TermValue = 6, TermUnit = LoanTermUnits.Months,
            StartDate = _loan.StartDate, PaymentDueDay = 1, Status = status
        };

        // Act
        await handler.Handle(Command(LoanStatuses.Inactive), CancellationToken.None);
        var inactive = _loan.Status;
        await handler.Handle(Command(LoanStatuses.FullyPaid), CancellationToken.None);

        // Assert
        inactive.Should().Be(LoanStatuses.Inactive);
        _loan.Status.Should().Be(LoanStatuses.Active);
        _loan.TotalAmount.Should().Be(60_000m);
    }

    [Fact]
    public async Task GetById_ReturnsBreakdownPaymentsAndDeductions()
    {
        // Arrange
        var payment = Pay(_loan, 1, 20_000m, Today.AddDays(-40));
        _loan.AdvanceDeductions.Add(new Domain.Entities.LoanAdvanceDeduction { LoanAdvanceDeductionId = Guid.NewGuid(), LoanId = _loan.LoanId, PeriodNumber = 2, Amount = 4_000m, DeductionDate = Today });
        LoanAllocator.Allocate(_loan);
        var handler = new GetByIdLoanQueryHandler(new Mock<ILogger<GetByIdLoanQueryHandler>>().Object, _mapper, _repositoryMock.Object);

        // Act
        var result = await handler.Handle(new GetByIdLoanQuery(_loan.LoanId), CancellationToken.None);

        // Assert
        result.Periods.Should().HaveCount(6);
        result.Payments.Should().ContainSingle().Which.AdvanceAmount.Should().Be(10_000m);
        result.AdvanceDeductions.Should().ContainSingle().Which.Amount.Should().Be(4_000m);
        result.AdvanceBalance.Should().Be(6_000m);
        result.LoanTypeName.Should().Be("Auto-Debit Loan");
        result.TermDisplay.Should().Be("6 Months");
    }

    [Fact]
    public async Task GetOverview_CombinesTheSelectedMonthAcrossLoans()
    {
        // Arrange
        var other = NewLoan(autoDeduct: false);
        other.StartDate = _loan.StartDate;
        other.PaymentDueDay = 1;
        Pay(_loan, 1, 10_000m, Today.AddDays(-1));
        LoanAllocator.Allocate(_loan);
        _repositoryMock.Setup(repo => repo.GetAllWithHistoryAsync(true)).ReturnsAsync(new[] { _loan, other });
        var month = LoanTerms.DueDate(_loan, 1);
        var handler = new GetLoanOverviewQueryHandler(new Mock<ILogger<GetLoanOverviewQueryHandler>>().Object, _mapper, _repositoryMock.Object);

        // Act
        var result = await handler.Handle(new GetLoanOverviewQuery { Month = month.ToString("yyyy-MM") }, CancellationToken.None);

        // Assert
        result.Summary.LoanCount.Should().Be(2);
        result.Summary.TotalBorrowed.Should().Be(120_000m);
        result.Summary.MonthlyObligation.Should().Be(20_000m);
        result.Month.Rows.Should().HaveCount(2);
        result.Month.TotalRequired.Should().Be(20_000m);
        result.Month.TotalCashPaid.Should().Be(10_000m);
        result.Month.TotalStillDue.Should().Be(10_000m);
    }


    private CreateLoanAdvanceAdjustmentCommandHandler AdjustmentHandler()
        => new(new Mock<ILogger<CreateLoanAdvanceAdjustmentCommandHandler>>().Object, _mapper, _userContextMock.Object, _repositoryMock.Object);

    [Fact]
    public async Task CreateWithdrawal_WithinTheAdvance_IsSavedAndReducesIt()
    {
        // Arrange: 10,000 advance after month 1; month 2 (due) takes it, so pay month 2 too.
        Pay(_loan, 1, 20_000m, Today.AddDays(-40));
        Pay(_loan, 2, 10_000m, Today.AddDays(-40));

        // Act
        await AdjustmentHandler().Handle(new CreateLoanAdvanceAdjustmentCommand { LoanId = _loan.LoanId, Type = LoanAdjustmentTypes.Withdrawal, AdjustmentDate = Today, Amount = 4_000m, Notes = " Borrowed " }, CancellationToken.None);

        // Assert
        var adjustment = _loan.AdvanceAdjustments.Single();
        adjustment.Notes.Should().Be("Borrowed");
        adjustment.CreatedBy.Should().Be("user@example.com");
        LoanAllocator.AdvanceBalance(_loan).Should().Be(6_000m);
        _repositoryMock.Verify(repo => repo.AddAdvanceAdjustment(adjustment), Times.Once);
        _repositoryMock.Verify(repo => repo.SaveChanges(), Times.Once);
    }

    [Fact]
    public async Task CreateWithdrawal_MoreThanTheAdvance_ThrowsConflictAndDoesNotSave()
    {
        // Arrange
        Pay(_loan, 1, 12_000m, Today.AddDays(-40));
        Pay(_loan, 2, 10_000m, Today.AddDays(-40));

        // Act
        Func<Task> act = () => AdjustmentHandler().Handle(new CreateLoanAdvanceAdjustmentCommand { LoanId = _loan.LoanId, Type = LoanAdjustmentTypes.Withdrawal, AdjustmentDate = Today, Amount = 5_000m }, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
        _repositoryMock.Verify(repo => repo.SaveChanges(), Times.Never);
    }
}
