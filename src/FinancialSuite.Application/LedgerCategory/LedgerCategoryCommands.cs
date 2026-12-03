using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.LedgerTransaction.Calculations;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LedgerCategory
{
    // ---------- Tree ----------

    public class GetLedgerCategoryTreeQuery : IRequest<LedgerCategoryTreeDto>
    {
    }

    public class GetLedgerCategoryTreeQueryHandler(ILogger<GetLedgerCategoryTreeQueryHandler> logger, ILedgerCategoryRepository repository)
        : IRequestHandler<GetLedgerCategoryTreeQuery, LedgerCategoryTreeDto>
    {
        public async Task<LedgerCategoryTreeDto> Handle(GetLedgerCategoryTreeQuery request, CancellationToken cancellationToken)
        {
            var tree = await repository.GetTreeAsync();
            var usage = await repository.GetUsageCountsAsync();

            List<LedgerCategoryNodeDto> Children(DropDownDetail node, string type, Guid? parentId, int depth)
                => node.ChildDropDownDetails
                    .OrderBy(x => x.DisplayValue)
                    .Select(x => new LedgerCategoryNodeDto
                    {
                        Id = x.DropDownDetailId,
                        ParentId = parentId,
                        TransactionType = type,
                        Code = x.Code,
                        Name = x.DisplayValue,
                        Path = LedgerCategoryTree.Path(x),
                        Depth = depth,
                        IsActive = x.IsActive,
                        IsSystem = DataOwnership.SystemCreators.Contains(x.CreatedBy),
                        UsageCount = usage.GetValueOrDefault(x.DropDownDetailId),
                        Children = depth >= 64 ? new List<LedgerCategoryNodeDto>() : Children(x, type, x.DropDownDetailId, depth + 1)
                    })
                    .ToList();

            List<LedgerCategoryNodeDto> Type(string transactionType)
            {
                var root = tree.FirstOrDefault(x => x.ParentDropDownDetailId == null && x.Code == TransactionTypeCodes.ToCode(transactionType) &&
                                                    x.DropDownCategory?.Value == DropDownCategoryValues.TransactionType);
                return root == null ? new List<LedgerCategoryNodeDto>() : Children(root, transactionType, null, 1);
            }

            return new LedgerCategoryTreeDto
            {
                IncomeCategories = Type(LedgerTransactionTypes.Income),
                ExpenseCategories = Type(LedgerTransactionTypes.Expense)
            };
        }
    }

    // ---------- Create ----------

    public class CreateLedgerCategoryCommand : IRequest<Guid>
    {
        public string TransactionType { get; set; } = string.Empty;
        // Null = a top-level category.
        public Guid? ParentId { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class CreateLedgerCategoryCommandValidator : AbstractValidator<CreateLedgerCategoryCommand>
    {
        public CreateLedgerCategoryCommandValidator()
        {
            RuleFor(x => x.TransactionType)
                .Must(value => LedgerTransactionTypes.All.Contains(value))
                .WithMessage("'Transaction Type' must be Income or Expense.");
            RuleFor(x => x.Name).Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage("'Name' must not be empty.").MaximumLength(100);
        }
    }

    public class CreateLedgerCategoryCommandHandler(ILogger<CreateLedgerCategoryCommandHandler> logger, IUserContext userContext, ILedgerCategoryRepository repository)
        : IRequestHandler<CreateLedgerCategoryCommand, Guid>
    {
        public async Task<Guid> Handle(CreateLedgerCategoryCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;
            var tree = await repository.GetTreeAsync();
            var list = await repository.GetListAsync(DropDownCategoryValues.TransactionCategory) ??
                       throw new ConflictException("The ledger categories are not set up yet; restart the API so the seeder adds them.");

            var parent = LedgerCategoryRules.Parent(tree, request.TransactionType, request.ParentId);
            var name = request.Name.Trim();
            LedgerCategoryRules.EnsureUniqueName(parent, name, null);

            var now = DateTime.Now;
            var node = new DropDownDetail
            {
                DropDownCategoryId = list.DropDownCategoryId,
                ParentDropDownDetail = parent,
                ParentDropDownDetailId = parent.DropDownDetailId,
                Code = LedgerCategoryRules.NewCode(parent, name),
                DisplayValue = name,
                IsActive = true,
                CreatedBy = currentUser.UserName,
                DateCreated = now,
                UpdatedBy = currentUser.UserName,
                DateUpdated = now
            };
            repository.Add(node);
            await repository.SaveChanges();
            return node.DropDownDetailId;
        }
    }

    // ---------- Update (rename / move) ----------

    public class UpdateLedgerCategoryCommand : IRequest
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        // Null = top-level. Moving keeps Money In / Money Out; the code is kept so seeded categories are still found.
        public Guid? ParentId { get; set; }
    }

    public class UpdateLedgerCategoryCommandValidator : AbstractValidator<UpdateLedgerCategoryCommand>
    {
        public UpdateLedgerCategoryCommandValidator()
        {
            RuleFor(x => x.Name).Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage("'Name' must not be empty.").MaximumLength(100);
        }
    }

    public class UpdateLedgerCategoryCommandHandler(ILogger<UpdateLedgerCategoryCommandHandler> logger, IUserContext userContext, ILedgerCategoryRepository repository)
        : IRequestHandler<UpdateLedgerCategoryCommand>
    {
        public async Task Handle(UpdateLedgerCategoryCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;
            var tree = await repository.GetTreeAsync();
            var node = LedgerCategoryRules.Node(tree, request.Id);
            var type = LedgerCategoryTree.TypeOf(node) ??
                       throw new ConflictException($"'{node.DisplayValue}' is not under Money In or Money Out.");

            var parent = LedgerCategoryRules.Parent(tree, type, request.ParentId);
            if (LedgerCategoryTree.IsDescendantOrSelf(parent, node.DropDownDetailId))
                throw new ConflictException("A category cannot be moved under itself or one of its subcategories.");

            var name = request.Name.Trim();
            LedgerCategoryRules.EnsureUniqueName(parent, name, node.DropDownDetailId);

            node.DisplayValue = name;
            node.ParentDropDownDetail = parent;
            node.ParentDropDownDetailId = parent.DropDownDetailId;
            node.UpdatedBy = currentUser.UserName;
            node.DateUpdated = DateTime.Now;
            await repository.SaveChanges();
        }
    }

    // ---------- Activate / deactivate ----------

    public class ToggleLedgerCategoryCommand : IRequest
    {
        public Guid Id { get; set; }
        // Inactive categories (and everything below them) are no longer offered; existing rows keep them.
        public bool IsActive { get; set; }
    }

    public class ToggleLedgerCategoryCommandHandler(ILogger<ToggleLedgerCategoryCommandHandler> logger, IUserContext userContext, ILedgerCategoryRepository repository)
        : IRequestHandler<ToggleLedgerCategoryCommand>
    {
        public async Task Handle(ToggleLedgerCategoryCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;
            var node = LedgerCategoryRules.Node(await repository.GetTreeAsync(), request.Id);

            node.IsActive = request.IsActive;
            node.UpdatedBy = currentUser.UserName;
            node.DateUpdated = DateTime.Now;
            await repository.SaveChanges();
        }
    }

    // ---------- Delete ----------

    public class DeleteLedgerCategoryCommand(Guid id) : IRequest
    {
        public Guid Id { get; } = id;
    }

    // Only an unused category without subcategories can be deleted; anything else is deactivated instead, so no
    // transaction ever loses its category.
    public class DeleteLedgerCategoryCommandHandler(ILogger<DeleteLedgerCategoryCommandHandler> logger, ILedgerCategoryRepository repository)
        : IRequestHandler<DeleteLedgerCategoryCommand>
    {
        public async Task Handle(DeleteLedgerCategoryCommand request, CancellationToken cancellationToken)
        {
            var node = LedgerCategoryRules.Node(await repository.GetTreeAsync(), request.Id);

            if (node.ChildDropDownDetails.Count > 0)
                throw new ConflictException($"'{node.DisplayValue}' has subcategories. Delete or move them first, or deactivate it instead.");
            if (await repository.IsInUseAsync(node.DropDownDetailId))
                throw new ConflictException($"'{node.DisplayValue}' is used by transactions, recurring payments or saved transactions. Deactivate it instead.");

            repository.Remove(node);
            await repository.SaveChanges();
        }
    }
}
