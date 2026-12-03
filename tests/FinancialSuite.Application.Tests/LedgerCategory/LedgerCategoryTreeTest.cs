using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using JetBrains.Annotations;
using Microsoft.Extensions.Logging;
using Moq;
using FinancialSuite.Application.LedgerCategory;
using FinancialSuite.Application.LedgerTransaction.Calculations;
using FinancialSuite.Application.LedgerTransaction.Commands;
using FinancialSuite.Application.LedgerTransaction.Dtos;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;
using Xunit;

namespace FinancialSuite.Application.Tests.LedgerCategory;

[TestSubject(typeof(LedgerCategoryTree))]
public class LedgerCategoryTreeTest
{
    private static readonly Domain.Entities.DropDownCategory TypeList = new() { DropDownCategoryId = Guid.NewGuid(), Value = DropDownCategoryValues.TransactionType };
    private static readonly Domain.Entities.DropDownCategory CategoryList = new() { DropDownCategoryId = Guid.NewGuid(), Value = DropDownCategoryValues.TransactionCategory };

    private readonly List<DropDownDetail> _tree = new();
    private readonly DropDownDetail _moneyIn;
    private readonly DropDownDetail _moneyOut;
    private readonly DropDownDetail _bills;
    private readonly DropDownDetail _electricity;
    private readonly DropDownDetail _salary;

    public LedgerCategoryTreeTest()
    {
        _moneyIn = Node("Money In", null, TransactionTypeCodes.MoneyIn);
        _moneyOut = Node("Money Out", null, TransactionTypeCodes.MoneyOut);
        _bills = Node("Bills", _moneyOut);
        _electricity = Node("Electricity", _bills);
        _salary = Node("Salary", _moneyIn);
    }

    private DropDownDetail Node(string name, DropDownDetail? parent, string? code = null, bool isActive = true)
    {
        var node = new DropDownDetail
        {
            DropDownDetailId = Guid.NewGuid(),
            Code = code ?? name.ToUpperInvariant(),
            DisplayValue = name,
            IsActive = isActive,
            DropDownCategory = parent == null ? TypeList : CategoryList,
            ParentDropDownDetail = parent,
            ParentDropDownDetailId = parent?.DropDownDetailId,
            CreatedBy = "Seeder"
        };
        parent?.ChildDropDownDetails.Add(node);
        _tree.Add(node);
        return node;
    }

    private Mock<ILedgerTransactionRepository> LedgerRepository()
    {
        var repository = new Mock<ILedgerTransactionRepository>();
        repository.Setup(r => r.GetCategoryNodeAsync(It.IsAny<Guid>())).ReturnsAsync((Guid id) => _tree.FirstOrDefault(x => x.DropDownDetailId == id));
        return repository;
    }

    private Mock<ILedgerCategoryRepository> CategoryRepository()
    {
        var repository = new Mock<ILedgerCategoryRepository>();
        repository.Setup(r => r.GetTreeAsync()).ReturnsAsync(_tree);
        repository.Setup(r => r.GetListAsync(DropDownCategoryValues.TransactionCategory)).ReturnsAsync(CategoryList);
        return repository;
    }

    private static IUserContext User()
    {
        var context = new Mock<IUserContext>();
        context.Setup(x => x.GetCurrentUser()).Returns(new CurrentUser("1", "user@example.com", [], null));
        return context.Object;
    }

    [Fact]
    public void TypePathAndTopLevel_FollowTheParentChain()
    {
        LedgerCategoryTree.TypeOf(_electricity).Should().Be(LedgerTransactionTypes.Expense);
        LedgerCategoryTree.TypeOf(_salary).Should().Be(LedgerTransactionTypes.Income);
        LedgerCategoryTree.TypeOf(_moneyOut).Should().BeNull();
        LedgerCategoryTree.Path(_electricity).Should().Be("Bills › Electricity");
        LedgerCategoryTree.TopLevel(_electricity).Should().BeSameAs(_bills);
        LedgerCategoryTree.Subtree(_bills).Should().BeEquivalentTo(new[] { _bills, _electricity });
    }

    [Fact]
    public void Describe_TwoLevels_GivesThePreTreeValues()
    {
        // Category = the old category list id (now the top-level node), detail = the old subcategory.
        var withSubcategory = new LedgerTransactionDto();
        LedgerCategoryTree.Describe(withSubcategory, _electricity);
        withSubcategory.CategoryId.Should().Be(_bills.DropDownDetailId);
        withSubcategory.CategoryName.Should().Be("Bills");
        withSubcategory.CategoryDetailId.Should().Be(_electricity.DropDownDetailId);
        withSubcategory.CategoryDetailName.Should().Be("Electricity");

        var categoryOnly = new LedgerTransactionDto();
        LedgerCategoryTree.Describe(categoryOnly, _salary);
        categoryOnly.CategoryId.Should().Be(_salary.DropDownDetailId);
        categoryOnly.CategoryDetailId.Should().BeNull();
        categoryOnly.CategoryDetailName.Should().BeEmpty();
    }

    [Fact]
    public async Task GetCategory_CategoryWithActiveSubcategories_ThrowsConflict()
    {
        Func<Task> act = () => LedgerLookup.GetCategoryAsync(LedgerRepository().Object, _bills.DropDownDetailId, LedgerTransactionTypes.Expense);
        await act.Should().ThrowAsync<ConflictException>().WithMessage("*subcategory*Bills*");
    }

    [Fact]
    public async Task GetCategory_OnlyInactiveSubcategories_AcceptsTheCategory()
    {
        var bonus = Node("Bonus", _moneyIn);
        Node("Old", bonus, isActive: false);

        var node = await LedgerLookup.GetCategoryAsync(LedgerRepository().Object, bonus.DropDownDetailId, LedgerTransactionTypes.Income);
        node.Should().BeSameAs(bonus);
    }

    [Fact]
    public async Task GetCategory_WrongType_ThrowsConflict()
    {
        Func<Task> act = () => LedgerLookup.GetCategoryAsync(LedgerRepository().Object, _electricity.DropDownDetailId, LedgerTransactionTypes.Income);
        await act.Should().ThrowAsync<ConflictException>().WithMessage("*money out*");
    }

    [Fact]
    public async Task GetCategory_RootOrUnknown_ThrowsNotFound()
    {
        Func<Task> root = () => LedgerLookup.GetCategoryAsync(LedgerRepository().Object, _moneyOut.DropDownDetailId, LedgerTransactionTypes.Expense);
        Func<Task> unknown = () => LedgerLookup.GetCategoryAsync(LedgerRepository().Object, Guid.NewGuid(), LedgerTransactionTypes.Expense);
        await root.Should().ThrowAsync<NotFoundException>();
        await unknown.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task CreateCategory_AddsAChildWithAStableUniqueCode()
    {
        var repository = CategoryRepository();
        DropDownDetail? added = null;
        repository.Setup(r => r.Add(It.IsAny<DropDownDetail>())).Callback<DropDownDetail>(x => added = x);
        Node("Utilities", _bills, code: "UTILITIES");
        var handler = new CreateLedgerCategoryCommandHandler(new Mock<ILogger<CreateLedgerCategoryCommandHandler>>().Object, User(), repository.Object);

        await handler.Handle(new CreateLedgerCategoryCommand { TransactionType = LedgerTransactionTypes.Expense, ParentId = _bills.DropDownDetailId, Name = "Utilities!" }, CancellationToken.None);

        added!.ParentDropDownDetailId.Should().Be(_bills.DropDownDetailId);
        added.DropDownCategoryId.Should().Be(CategoryList.DropDownCategoryId);
        added.Code.Should().Be("UTILITIES_2");
        added.CreatedBy.Should().Be("user@example.com");
        repository.Verify(r => r.SaveChanges(), Times.Once);
    }

    [Fact]
    public async Task CreateCategory_DuplicateNameOrOtherType_ThrowsConflict()
    {
        var handler = new CreateLedgerCategoryCommandHandler(new Mock<ILogger<CreateLedgerCategoryCommandHandler>>().Object, User(), CategoryRepository().Object);

        Func<Task> duplicate = () => handler.Handle(new CreateLedgerCategoryCommand { TransactionType = LedgerTransactionTypes.Expense, ParentId = _bills.DropDownDetailId, Name = " electricity " }, CancellationToken.None);
        Func<Task> otherType = () => handler.Handle(new CreateLedgerCategoryCommand { TransactionType = LedgerTransactionTypes.Income, ParentId = _bills.DropDownDetailId, Name = "Tips" }, CancellationToken.None);

        await duplicate.Should().ThrowAsync<ConflictException>();
        await otherType.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task UpdateCategory_MoveUnderItsOwnSubcategory_ThrowsConflict()
    {
        var handler = new UpdateLedgerCategoryCommandHandler(new Mock<ILogger<UpdateLedgerCategoryCommandHandler>>().Object, User(), CategoryRepository().Object);

        Func<Task> act = () => handler.Handle(new UpdateLedgerCategoryCommand { Id = _bills.DropDownDetailId, Name = "Bills", ParentId = _electricity.DropDownDetailId }, CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task UpdateCategory_RenameAndMoveToTopLevel_KeepsTheCode()
    {
        var repository = CategoryRepository();
        var handler = new UpdateLedgerCategoryCommandHandler(new Mock<ILogger<UpdateLedgerCategoryCommandHandler>>().Object, User(), repository.Object);

        await handler.Handle(new UpdateLedgerCategoryCommand { Id = _electricity.DropDownDetailId, Name = "Power", ParentId = null }, CancellationToken.None);

        _electricity.DisplayValue.Should().Be("Power");
        _electricity.Code.Should().Be("ELECTRICITY");
        _electricity.ParentDropDownDetailId.Should().Be(_moneyOut.DropDownDetailId);
        repository.Verify(r => r.SaveChanges(), Times.Once);
    }

    [Fact]
    public async Task DeleteCategory_WithChildrenOrInUse_ThrowsConflict()
    {
        var repository = CategoryRepository();
        repository.Setup(r => r.IsInUseAsync(_electricity.DropDownDetailId)).ReturnsAsync(true);
        var handler = new DeleteLedgerCategoryCommandHandler(new Mock<ILogger<DeleteLedgerCategoryCommandHandler>>().Object, repository.Object);

        Func<Task> withChildren = () => handler.Handle(new DeleteLedgerCategoryCommand(_bills.DropDownDetailId), CancellationToken.None);
        Func<Task> inUse = () => handler.Handle(new DeleteLedgerCategoryCommand(_electricity.DropDownDetailId), CancellationToken.None);

        await withChildren.Should().ThrowAsync<ConflictException>();
        await inUse.Should().ThrowAsync<ConflictException>();
        repository.Verify(r => r.Remove(It.IsAny<DropDownDetail>()), Times.Never);
    }
}
