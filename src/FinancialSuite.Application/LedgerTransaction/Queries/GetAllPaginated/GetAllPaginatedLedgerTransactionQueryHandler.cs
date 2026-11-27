using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Common;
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
                CategoryId = request.CategoryId,
                CategoryDetailId = request.CategoryDetailId,
                PaymentMethodId = request.PaymentMethodId,
                ScheduledPaymentId = request.ScheduledPaymentId,
                SearchPhrase = request.SearchPhrase
            };

            var (data, totalCount) = await repository.GetAllMatchingAsync(filter, request.PageSize, request.PageNumber, request.SortBy, request.SortDirection);

            var resultDto = mapper.Map<IEnumerable<LedgerTransactionDto>>(data);
            return new PagedResult<LedgerTransactionDto>(resultDto, totalCount, request.PageSize, request.PageNumber);
        }
    }
}
