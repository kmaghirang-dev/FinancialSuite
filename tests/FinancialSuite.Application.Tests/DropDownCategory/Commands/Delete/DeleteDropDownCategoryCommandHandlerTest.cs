using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using FluentAssertions;
using JetBrains.Annotations;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using FinancialSuite.Application.DropDownCategory.Commands.Delete;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.Tests.DropDownCategory.Commands.Delete;

[TestSubject(typeof(DeleteDropDownCategoryCommandHandler))]
public class DeleteDropDownCategoryCommandHandlerTest
{
    private readonly Mock<IDropDownCategoryRepository> _repositoryMock;
    private readonly Mock<IDropDownDetailsRepository> _detailsRepositoryMock = new();
    private readonly DeleteDropDownCategoryCommandHandler _handler;

    public DeleteDropDownCategoryCommandHandlerTest()
    {
        var loggerMock = new Mock<ILogger<DeleteDropDownCategoryCommandHandler>>();
        var mapperMock = new Mock<IMapper>();
        _repositoryMock = new Mock<IDropDownCategoryRepository>();
        _handler = new DeleteDropDownCategoryCommandHandler(
            loggerMock.Object,
            mapperMock.Object,
            _repositoryMock.Object,
            _detailsRepositoryMock.Object);
    }

    [Fact]
    public async Task Handle_ForExistingDropDownCategory_DeletesDropDownCategory()
    {
        // Arrange
        var id = Guid.NewGuid();
        var data = new Domain.Entities.DropDownCategory { DropDownCategoryId = id };

        _repositoryMock.Setup(repo => repo.GetByIdAsync(id))
            .ReturnsAsync(data);

        // Act
        await _handler.Handle(new DeleteDropDownCategoryCommand(id), CancellationToken.None);

        // Assert
        _repositoryMock.Verify(repo => repo.DeleteAsync(data), Times.Once);
    }

    [Fact]
    public async Task Handle_WithNonExistingDropDownCategory_ShouldThrowNotFoundException()
    {
        // Arrange
        var id = Guid.NewGuid();

        _repositoryMock.Setup(repo => repo.GetByIdAsync(id))
            .ReturnsAsync((Domain.Entities.DropDownCategory)null);

        // Act
        Func<Task> act = () => _handler.Handle(new DeleteDropDownCategoryCommand(id), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage($"The DropDownCategory with ID {id} was not found.");
        _repositoryMock.Verify(repo => repo.DeleteAsync(It.IsAny<Domain.Entities.DropDownCategory>()), Times.Never);
    }

    [Theory]
    [InlineData("PaymentMethod")]
    [InlineData("TransactionCategory")]
    [InlineData("Expense.Bills")]
    public async Task Handle_SystemOrLegacyLedgerList_ThrowsConflict(string value)
    {
        // Arrange
        var id = Guid.NewGuid();
        _repositoryMock.Setup(repo => repo.GetByIdAsync(id)).ReturnsAsync(new Domain.Entities.DropDownCategory { DropDownCategoryId = id, Value = value });

        // Act
        Func<Task> act = () => _handler.Handle(new DeleteDropDownCategoryCommand(id), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
        _repositoryMock.Verify(repo => repo.DeleteAsync(It.IsAny<Domain.Entities.DropDownCategory>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ValueInUse_ThrowsConflict()
    {
        // Arrange
        var id = Guid.NewGuid();
        var data = new Domain.Entities.DropDownCategory { DropDownCategoryId = id, Value = "Colors", DropDownDetails = [new Domain.Entities.DropDownDetail { DropDownDetailId = Guid.NewGuid() }] };
        _repositoryMock.Setup(repo => repo.GetByIdAsync(id)).ReturnsAsync(data);
        _detailsRepositoryMock.Setup(repo => repo.IsInUseAsync(It.IsAny<IReadOnlyCollection<Guid>>(), id)).ReturnsAsync(true);

        // Act
        Func<Task> act = () => _handler.Handle(new DeleteDropDownCategoryCommand(id), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
        _repositoryMock.Verify(repo => repo.DeleteAsync(It.IsAny<Domain.Entities.DropDownCategory>()), Times.Never);
    }
}
