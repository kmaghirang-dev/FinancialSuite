using MediatR;
using FinancialSuite.Application.Common;
using FinancialSuite.Application.LedgerTransaction.Dtos;

namespace FinancialSuite.Application.LedgerTransaction.Queries.GetAllPaginated
{
    public class GetAllPaginatedLedgerTransactionQuery : IRequest<PagedResult<LedgerTransactionDto>>
    {
        // Inclusive transaction date range; either end may be left open.
        public DateOnly? From { get; set; }
        public DateOnly? To { get; set; }
        public string? TransactionType { get; set; }
        // Any category node; rows in it or below it match.
        public Guid? CategoryId { get; set; }
        public Guid? PaymentMethodId { get; set; }
        public Guid? ScheduledPaymentId { get; set; }
        public string? SearchPhrase { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public string? SortBy { get; set; }
        public SortDirection SortDirection { get; set; }
    }
}
