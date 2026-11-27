using System;
using System.Collections.Generic;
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
using FinancialSuite.Application.Loan.Commands.Create;
using FinancialSuite.Application.Loan.Dtos;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Repositories;
using Xunit;

namespace FinancialSuite.API.Tests.Controllers;

[TestSubject(typeof(LoanController))]
public class LoanControllerTest : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly Mock<ILoanRepository> _repositoryMock = new();
    private readonly Mock<IUserContext> _userContextMock = new();
    private readonly Domain.Entities.Loan _loan;

    public LoanControllerTest(WebApplicationFactory<Program> factory)
    {
        _userContextMock.Setup(uc => uc.GetCurrentUser()).Returns(new CurrentUser("1", "test@example.com", [UserRoles.User], null));

        _loan = new Domain.Entities.Loan
        {
            LoanId = Guid.NewGuid(), Name = "Car Loan", TotalAmount = 60_000m, MonthlyAmortization = 10_000m, TermMonths = 6, TermUnit = LoanTermUnits.Months,
            StartDate = new DateOnly(2026, 1, 1), PaymentDueDay = 25, Status = LoanStatuses.Active, IsActive = true,
            LoanType = new Domain.Entities.DropDownDetail { DisplayValue = "Auto-Debit Loan", SupportsAutoDeduction = true }
        };
        _loan.Payments.Add(new Domain.Entities.LoanPayment { LoanPaymentId = Guid.NewGuid(), LoanId = _loan.LoanId, PeriodNumber = 1, PaymentDate = new DateOnly(2026, 1, 20), Amount = 20_000m, AppliedAmount = 10_000m, AdvanceAmount = 10_000m });
        _repositoryMock.Setup(repo => repo.GetWithHistoryAsync(_loan.LoanId)).ReturnsAsync(_loan);
        _repositoryMock.Setup(repo => repo.GetAllWithHistoryAsync(true)).ReturnsAsync(new List<Domain.Entities.Loan> { _loan });

        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.Replace(ServiceDescriptor.Singleton<IPolicyEvaluator, FakePolicyEvaluator>());
                services.Replace(ServiceDescriptor.Scoped(typeof(ILoanRepository), _ => _repositoryMock.Object));
                services.Replace(ServiceDescriptor.Scoped(typeof(IUserContext), _ => _userContextMock.Object));
            });
        });
    }

    [Fact]
    public async Task GetOverview_Returns200OkWithSummaryAndMonth()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var result = await client.GetAsync("api/loans/overview?month=2026-01", TestContext.Current.CancellationToken);
        var overview = await result.Content.ReadFromJsonAsync<LoanOverviewDto>(TestContext.Current.CancellationToken);

        // Assert
        result.StatusCode.Should().Be(HttpStatusCode.OK);
        overview!.Summary.TotalPaid.Should().Be(20_000m);
        overview.Loans.Should().ContainSingle().Which.LoanTypeName.Should().Be("Auto-Debit Loan");
        overview.Month.Rows.Should().ContainSingle().Which.Status.Should().Be("Overpaid");
    }

    [Fact]
    public async Task GetOverview_WithInvalidMonth_Returns400BadRequest()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var result = await client.GetAsync("api/loans/overview?month=2026-13", TestContext.Current.CancellationToken);

        // Assert
        result.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetById_Returns200OkWithMonthlyBreakdown()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var result = await client.GetAsync($"api/loans/{_loan.LoanId}", TestContext.Current.CancellationToken);
        var loan = await result.Content.ReadFromJsonAsync<LoanDetailDto>(TestContext.Current.CancellationToken);

        // Assert
        result.StatusCode.Should().Be(HttpStatusCode.OK);
        loan!.Periods.Should().HaveCount(6);
        loan.Payments.Should().ContainSingle();
    }

    [Fact]
    public async Task GetById_UnknownLoan_Returns404NotFound()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var result = await client.GetAsync($"api/loans/{Guid.NewGuid()}", TestContext.Current.CancellationToken);

        // Assert
        result.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Create_WithOnlyOneOfAmountAmortizationAndTerm_Returns400BadRequest()
    {
        // Arrange
        var client = _factory.CreateClient();
        var command = new CreateLoanCommand { Name = "Car", LoanTypeId = Guid.NewGuid(), TotalAmount = 100_000m, TermUnit = LoanTermUnits.Months, StartDate = new DateOnly(2026, 1, 1), PaymentDueDay = 25 };

        // Act
        var result = await client.PostAsJsonAsync("api/loans", command, TestContext.Current.CancellationToken);

        // Assert
        result.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
