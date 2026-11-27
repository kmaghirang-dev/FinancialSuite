using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using JetBrains.Annotations;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using FinancialSuite.API.Controllers;
using FinancialSuite.Application.CreditCard.Dtos;
using FinancialSuite.Application.CreditCardInstallmentPlan.Commands.Create;
using FinancialSuite.Application.CreditCardInstallmentPlan.Dtos;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Repositories;
using Xunit;

namespace FinancialSuite.API.Tests.Controllers;

[TestSubject(typeof(CreditCardInstallmentPlanController))]
public class CreditCardInstallmentPlanControllerTest : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly Mock<ICreditCardRepository> _cardRepositoryMock = new();
    private readonly Mock<ICreditCardInstallmentPlanRepository> _planRepositoryMock = new();
    private readonly Mock<IUserContext> _userContextMock = new();
    private readonly Domain.Entities.CreditCard _card;
    private readonly Domain.Entities.CreditCardInstallmentPlan _plan;

    // 120,000 on Sep 30; Oct: paid 20,000, 100,000 converted into 10 x 10,000 (first charge Oct 20); SOA 40,000.
    public CreditCardInstallmentPlanControllerTest(WebApplicationFactory<Program> factory)
    {
        _userContextMock.Setup(uc => uc.GetCurrentUser()).Returns(new CurrentUser("1", "test@example.com", [UserRoles.User], null));

        _card = new Domain.Entities.CreditCard { CreditCardId = Guid.NewGuid(), Name = "Metrobank", InitialBalance = 120_000m, InitialBalanceDate = new DateOnly(2026, 9, 30), IsActive = true };
        _card.Statements.Add(new Domain.Entities.CreditCardStatement { CreditCardStatementId = Guid.NewGuid(), CreditCardId = _card.CreditCardId, StatementDate = new DateOnly(2026, 10, 31), PeriodStartDate = new DateOnly(2026, 10, 1), PeriodEndDate = new DateOnly(2026, 10, 31), ClosingBalance = 40_000m, Purchases = 30_000m });
        _card.Payments.Add(new Domain.Entities.CreditCardPayment { CreditCardPaymentId = Guid.NewGuid(), CreditCardId = _card.CreditCardId, PaymentDate = new DateOnly(2026, 10, 10), Amount = 20_000m });
        _plan = new Domain.Entities.CreditCardInstallmentPlan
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
        _card.InstallmentPlans.Add(_plan);

        _cardRepositoryMock.Setup(repo => repo.GetByIdAsync(_card.CreditCardId)).ReturnsAsync(_card);
        _cardRepositoryMock.Setup(repo => repo.GetAllWithHistoryAsync(true)).ReturnsAsync(new List<Domain.Entities.CreditCard> { _card });
        _planRepositoryMock.Setup(repo => repo.GetByIdAsync(_plan.CreditCardInstallmentPlanId)).ReturnsAsync(_plan);
        _planRepositoryMock.Setup(repo => repo.CreateAsync(It.IsAny<Domain.Entities.CreditCardInstallmentPlan>())).ReturnsAsync(Guid.NewGuid());

        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.Replace(ServiceDescriptor.Singleton<IPolicyEvaluator, FakePolicyEvaluator>());
                services.Replace(ServiceDescriptor.Scoped(typeof(ICreditCardRepository), _ => _cardRepositoryMock.Object));
                services.Replace(ServiceDescriptor.Scoped(typeof(ICreditCardInstallmentPlanRepository), _ => _planRepositoryMock.Object));
                services.Replace(ServiceDescriptor.Scoped(typeof(IUserContext), _ => _userContextMock.Object));
            });
        });
    }

    private CreateCreditCardInstallmentPlanCommand ValidCommand() => new()
    {
        CreditCardId = _card.CreditCardId,
        ConversionDate = new DateOnly(2026, 10, 12),
        ConvertedAmount = 100_000m,
        TermMonths = 10,
        MonthlyAmortization = 10_000m,
        FirstBillingDate = new DateOnly(2026, 10, 20)
    };

    [Fact]
    public async Task Create_ForValidPlan_Returns201Created()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var result = await client.PostAsJsonAsync("api/credit-card-installment-plans", ValidCommand(), TestContext.Current.CancellationToken);

        // Assert
        result.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Create_WithAmortizationBelowThePrincipal_Returns400BadRequest()
    {
        // Arrange
        var client = _factory.CreateClient();
        var command = ValidCommand();
        command.MonthlyAmortization = 5_000m;

        // Act
        var result = await client.PostAsJsonAsync("api/credit-card-installment-plans", command, TestContext.Current.CancellationToken);

        // Assert
        result.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetById_Returns200OkWithTheSchedule()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var result = await client.GetAsync($"api/credit-card-installment-plans/{_plan.CreditCardInstallmentPlanId}", TestContext.Current.CancellationToken);
        var plan = await result.Content.ReadFromJsonAsync<CreditCardInstallmentPlanDto>(TestContext.Current.CancellationToken);

        // Assert
        result.StatusCode.Should().Be(HttpStatusCode.OK);
        plan!.Schedule.Should().HaveCount(10);
        plan.ConvertedAmount.Should().Be(100_000m);
    }

    [Fact]
    public async Task GetOverview_WithAConversion_ReturnsTheAdjustedDebtMovement()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var result = await client.GetAsync("api/credit-cards/overview?to=2026-10-31", TestContext.Current.CancellationToken);
        var overview = await result.Content.ReadFromJsonAsync<CreditCardOverviewDto>(TestContext.Current.CancellationToken);

        // Assert
        result.StatusCode.Should().Be(HttpStatusCode.OK);
        overview!.Summary.NetDebtMovement.Should().Be(-80_000m);
        overview.Summary.AdjustedDebtMovement.Should().Be(10_000m);
        overview.Summary.DebtStatus.Should().Be("Increased");
        var october = overview.Cards.Single().Periods.Single();
        october.InstallmentConversions.Should().Be(100_000m);
        october.ReconciliationDifference.Should().Be(0m);
    }
}
