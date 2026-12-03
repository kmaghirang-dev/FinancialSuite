using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Common;
using FinancialSuite.Application.LedgerTransaction.Calculations;
using FinancialSuite.Application.LedgerTransaction.Dtos;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LedgerTransaction.Queries.GetAllPaginated
{
    public class GetAllPaginatedLedgerTransactionQueryHandler(ILogger<GetAllPaginatedLedgerTransactionQueryHandler> logger, IMapper mapper, ILedgerTransactionRepository repository) : IRequestHandler<GetAllPaginatedLedgerTransactionQuery, PagedResult<LedgerTransactionDto>>
    {
        public async Task<PagedResult<LedgerTransactionDto>> Handle(GetAllPaginatedLedgerTransactionQuery request, CancellationToken cancellationToken)
        {
            var filter = new LedgerTransactionFilter
            {
                From = request.From,
                To = request.To,
                TransactionType = request.TransactionType,
                CategoryIds = await CategoryIdsAsync(request.CategoryId),
                PaymentMethodId = request.PaymentMethodId,
                ScheduledPaymentId = request.ScheduledPaymentId,
                SearchPhrase = request.SearchPhrase
            };

            var (data, totalCount) = await repository.GetAllMatchingAsync(filter, request.PageSize, request.PageNumber, request.SortBy, request.SortDirection);

            var resultDto = mapper.Map<IEnumerable<LedgerTransactionDto>>(data);
            return new PagedResult<LedgerTransactionDto>(resultDto, totalCount, request.PageSize, request.PageNumber);
        }

        // A category filter matches the category and everything below it; an unknown id matches nothing.
        private async Task<IReadOnlyCollection<Guid>?> CategoryIdsAsync(Guid? categoryId)
        {
            if (categoryId == null) return null;
            var node = await repository.GetCategoryNodeAsync(categoryId.Value);
            return node == null ? new[] { categoryId.Value } : LedgerCategoryTree.Subtree(node).Select(x => x.DropDownDetailId).ToList();
        }
    }
}
