using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.LedgerTransaction.Calculations;
using FinancialSuite.Application.LedgerTransaction.Dtos;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LedgerTransaction.Queries.GetOptions
{
    public class GetLedgerOptionsQueryHandler(ILogger<GetLedgerOptionsQueryHandler> logger, ILedgerTransactionRepository repository) : IRequestHandler<GetLedgerOptionsQuery, LedgerOptionsDto>
    {
        public async Task<LedgerOptionsDto> Handle(GetLedgerOptionsQuery request, CancellationToken cancellationToken)
        {
            var paymentMethodList = await repository.GetDropDownCategoryByValueAsync(DropDownCategoryValues.PaymentMethod);
            var paymentMethods = paymentMethodList == null || !paymentMethodList.IsActive
                ? new List<DropDownDetail>()
                : (paymentMethodList.DropDownDetails ?? new List<DropDownDetail>()).Where(x => x.IsActive).OrderBy(x => x.DisplayValue).ToList();

            var tree = await repository.GetCategoryTreeAsync();

            return new LedgerOptionsDto
            {
                MoneyInPaymentMethods = paymentMethods.Where(x => x.ForMoneyIn).Select(ToOption).ToList(),
                MoneyOutPaymentMethods = paymentMethods.Where(x => x.ForMoneyOut).Select(ToOption).ToList(),
                IncomeCategories = Categories(tree, TransactionTypeCodes.MoneyIn),
                ExpenseCategories = Categories(tree, TransactionTypeCodes.MoneyOut)
            };
        }

        private static List<LedgerCategoryOptionDto> Categories(IEnumerable<DropDownDetail> tree, string typeCode)
        {
            var root = tree.FirstOrDefault(x => x.ParentDropDownDetailId == null && x.Code == typeCode &&
                                                x.DropDownCategory?.Value == DropDownCategoryValues.TransactionType);
            return root == null ? new List<LedgerCategoryOptionDto>() : Children(root);
        }

        // Inactive categories are left out together with everything below them.
        private static List<LedgerCategoryOptionDto> Children(DropDownDetail node)
            => node.ChildDropDownDetails
                .Where(x => x.IsActive)
                .OrderBy(x => x.DisplayValue)
                .Select(x => new LedgerCategoryOptionDto
                {
                    Id = x.DropDownDetailId,
                    Code = x.Code,
                    Name = x.DisplayValue,
                    Path = LedgerCategoryTree.Path(x),
                    Children = Children(x)
                })
                .ToList();

        private static LedgerOptionDto ToOption(DropDownDetail detail)
            => new LedgerOptionDto { Id = detail.DropDownDetailId, Code = detail.Code, Name = detail.DisplayValue };
    }
}
