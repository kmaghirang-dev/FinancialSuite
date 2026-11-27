using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using FluentAssertions;
using JetBrains.Annotations;
using Microsoft.Extensions.Logging;
using Moq;
using FinancialSuite.Application.CreditCard.Calculations;
using FinancialSuite.Application.CreditCardInstallmentPlan.Commands.Create;
using FinancialSuite.Application.CreditCardInstallmentPlan.Commands.Delete;
using FinancialSuite.Application.CreditCardInstallmentPlan.Commands.Update;
using FinancialSuite.Application.CreditCardInstallmentPlan.Dtos;
using FinancialSuite.Application.CreditCardInstallmentPlan.Queries.GetAll;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;
using Xunit;

namespace FinancialSuite.Application.Tests.CreditCardInstallmentPlan;

[TestSubject(typeof(CreateCreditCardInstallmentPlanCommandHandler))]
public class CreditCardInstallmentPlanHandlersTest
{
    private readonly Mock<ICreditCardRepository> _cardRepositoryMock = new();
    private readonly Mock<ICreditCardInstallmentPlanRepository> _repositoryMock = new();
    private readonly IMapper _mapper = new MapperConfiguration(cfg => cfg.AddProfile<CreditCardInstallmentPlanProfile>()).CreateMapper();
    private readonly Mock<IUserContext> _userContextMock = new();
    private readonly Domain.Entities.CreditCard _card = new() { CreditCardId = Guid.NewGuid(), Name = "BPI", InitialBalanceDate = new DateOnly(2026, 9, 30) };

    public CreditCardInstallmentPlanHandlersTest()
    {
        _userContextMock.Setup(uc => uc.GetCurrentUser()).Returns(new CurrentUser("1", "user@example.com", [], null));
        _cardRepositoryMock.Setup(repo => repo.GetByIdAsync(_card.CreditCardId)).ReturnsAsync(_card);
    }

    private CreateCreditCardInstallmentPlanCommand ValidCommand() => new()
    {
        CreditCardId = _card.CreditCardId,
        ConversionDate = new DateOnly(2026, 10, 12),
        ConvertedAmount = 100_000m,
        TermMonths = 10,
        MonthlyAmortization = 10_000m,
        ProcessingFee = 0m,
        FirstBillingDate = new DateOnly(2026, 10, 20),
        Reference = " BT-123 ",
        Notes = null
    };

    private Domain.Entities.CreditCardInstallmentPlan StoredPlan() => new()
    {
        CreditCardInstallmentPlanId = Guid.NewGuid(),
        CreditCardId = _card.CreditCardId,
        CreditCard = _card,
        ConversionDate = new DateOnly(2026, 10, 12),
        ConvertedAmount = 100_000m,
        TermMonths = 10,
        MonthlyAmortization = 10_000m,
        FirstBillingDate = new DateOnly(2026, 10, 20)
    };

    [Fact]
    public async Task Create_ForValidPlan_SavesItWithTrimmedTextAndTheCurrentUser()
    {
        // Arrange
        Domain.Entities.CreditCardInstallmentPlan created = null;
        _repositoryMock.Setup(repo => repo.CreateAsync(It.IsAny<Domain.Entities.CreditCardInstallmentPlan>()))
            .Callback<Domain.Entities.CreditCardInstallmentPlan>(plan => created = plan)
            .ReturnsAsync(Guid.NewGuid());
        var handler = new CreateCreditCardInstallmentPlanCommandHandler(new Mock<ILogger<CreateCreditCardInstallmentPlanCommandHandler>>().Object, _mapper, _userContextMock.Object, _repositoryMock.Object, _cardRepositoryMock.Object);

        // Act
        await handler.Handle(ValidCommand(), CancellationToken.None);

        // Assert
        created.Should().NotBeNull();
        created!.ConvertedAmount.Should().Be(100_000m);
        created.TermMonths.Should().Be(10);
        created.Reference.Should().Be("BT-123");
        created.Notes.Should().BeEmpty();
        created.CreatedBy.Should().Be("user@example.com");
    }

    [Fact]
    public async Task Create_ForUnknownCard_ShouldThrowNotFoundException()
    {
        // Arrange
        var command = ValidCommand();
        command.CreditCardId = Guid.NewGuid();
        var handler = new CreateCreditCardInstallmentPlanCommandHandler(new Mock<ILogger<CreateCreditCardInstallmentPlanCommandHandler>>().Object, _mapper, _userContextMock.Object, _repositoryMock.Object, _cardRepositoryMock.Object);

        // Act
        var act = () => handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
        _repositoryMock.Verify(repo => repo.CreateAsync(It.IsAny<Domain.Entities.CreditCardInstallmentPlan>()), Times.Never);
    }

    [Fact]
    public async Task Update_ForExistingPlan_AppliesTheChangesAndSaves()
    {
        // Arrange
        var plan = StoredPlan();
        _repositoryMock.Setup(repo => repo.GetByIdAsync(plan.CreditCardInstallmentPlanId)).ReturnsAsync(plan);
        var handler = new UpdateCreditCardInstallmentPlanCommandHandler(new Mock<ILogger<UpdateCreditCardInstallmentPlanCommandHandler>>().Object, _mapper, _userContextMock.Object, _repositoryMock.Object, _cardRepositoryMock.Object);

        // Act
        await handler.Handle(new UpdateCreditCardInstallmentPlanCommand
        {
            CreditCardInstallmentPlanId = plan.CreditCardInstallmentPlanId,
            CreditCardId = _card.CreditCardId,
            ConversionDate = plan.ConversionDate,
            ConvertedAmount = 100_000m,
            TermMonths = 10,
            MonthlyAmortization = 10_000m,
            FirstBillingDate = plan.FirstBillingDate,
            PreTerminationDate = new DateOnly(2026, 11, 5)
        }, CancellationToken.None);

        // Assert
        plan.PreTerminationDate.Should().Be(new DateOnly(2026, 11, 5));
        plan.UpdatedBy.Should().Be("user@example.com");
        _repositoryMock.Verify(repo => repo.SaveChanges(), Times.Once);
    }

    [Fact]
    public async Task Delete_ForUnknownPlan_ShouldThrowNotFoundException()
    {
        // Arrange
        var handler = new DeleteCreditCardInstallmentPlanCommandHandler(new Mock<ILogger<DeleteCreditCardInstallmentPlanCommandHandler>>().Object, _repositoryMock.Object);

        // Act
        var act = () => handler.Handle(new DeleteCreditCardInstallmentPlanCommand(Guid.NewGuid()), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task GetAll_ReturnsEachPlanWithItsScheduleAndRemainingObligation()
    {
        // Arrange
        var plan = StoredPlan();
        _repositoryMock.Setup(repo => repo.GetAllByCardAsync(_card.CreditCardId)).ReturnsAsync(new List<Domain.Entities.CreditCardInstallmentPlan> { plan });
        var handler = new GetAllCreditCardInstallmentPlanQueryHandler(new Mock<ILogger<GetAllCreditCardInstallmentPlanQueryHandler>>().Object, _mapper, _repositoryMock.Object);

        // Act
        var result = (await handler.Handle(new GetAllCreditCardInstallmentPlanQuery { CreditCardId = _card.CreditCardId }, CancellationToken.None)).Single();

        // Assert
        result.CreditCardName.Should().Be("BPI");
        result.Schedule.Should().HaveCount(10);
        result.IsPreExisting.Should().BeFalse();
        result.UnbilledPrincipal.Should().Be(result.ConvertedAmount - result.PrincipalBilled);
        result.RemainingObligation.Should().Be(result.UnbilledPrincipal + result.RemainingInterest);
        result.Status.Should().BeOneOf(InstallmentPlanStatus.Active, InstallmentPlanStatus.Completed);
    }

    [Fact]
    public void Validator_ValidPlan_HasNoErrors()
        => new CreateCreditCardInstallmentPlanCommandValidator().Validate(ValidCommand()).IsValid.Should().BeTrue();

    [Fact]
    public void Validator_AmortizationThatDoesNotCoverThePrincipal_IsRejected()
    {
        // Arrange
        var command = ValidCommand();
        command.MonthlyAmortization = 9_999.99m;

        // Act
        var result = new CreateCreditCardInstallmentPlanCommandValidator().Validate(command);

        // Assert
        result.Errors.Should().ContainSingle(e => e.PropertyName == nameof(command.MonthlyAmortization));
    }

    [Fact]
    public void Validator_FirstBillingBeforeTheConversion_IsRejected()
    {
        // Arrange
        var command = ValidCommand();
        command.FirstBillingDate = new DateOnly(2026, 10, 1);

        // Act
        var result = new CreateCreditCardInstallmentPlanCommandValidator().Validate(command);

        // Assert
        result.Errors.Should().ContainSingle(e => e.PropertyName == nameof(command.FirstBillingDate));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(121)]
    public void Validator_TermOutOfRange_IsRejected(int term)
    {
        // Arrange
        var command = ValidCommand();
        command.TermMonths = term;
        command.MonthlyAmortization = 1_000_000m;

        // Act
        var result = new CreateCreditCardInstallmentPlanCommandValidator().Validate(command);

        // Assert
        result.Errors.Should().Contain(e => e.PropertyName == nameof(command.TermMonths));
    }
}
