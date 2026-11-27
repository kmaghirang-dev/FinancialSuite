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
            var categories = (await repository.GetLedgerDropDownCategoriesAsync()).ToList();
            var paymentMethods = categories
                .Where(x => x.Value == DropDownCategoryValues.PaymentMethod)
                .SelectMany(x => x.DropDownDetails ?? new List<DropDownDetail>())
                .OrderBy(x => x.DisplayValue)
                .ToList();

            return new LedgerOptionsDto
            {
                MoneyInPaymentMethods = paymentMethods.Where(x => x.ForMoneyIn).Select(ToOption).ToList(),
                MoneyOutPaymentMethods = paymentMethods.Where(x => x.ForMoneyOut).Select(ToOption).ToList(),
                IncomeCategories = Categories(categories, LedgerTransactionTypes.Income),
                ExpenseCategories = Categories(categories, LedgerTransactionTypes.Expense)
            };
        }

        private static List<LedgerCategoryOptionDto> Categories(IEnumerable<Domain.Entities.DropDownCategory> categories, string transactionType)
            => categories
                .Where(x => LedgerCategories.TypeOf(x.Value) == transactionType)
                .Select(x => new LedgerCategoryOptionDto
                {
                    CategoryId = x.DropDownCategoryId,
                    Name = LedgerCategories.DisplayName(x.Value),
                    Subcategories = (x.DropDownDetails ?? new List<DropDownDetail>()).Select(ToOption).ToList()
                })
                .OrderBy(x => x.Name)
                .ToList();

        private static LedgerOptionDto ToOption(DropDownDetail detail)
            => new LedgerOptionDto { Id = detail.DropDownDetailId, Code = detail.Code, Name = detail.DisplayValue };
    }
}
