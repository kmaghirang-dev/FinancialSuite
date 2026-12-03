using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.SavedTransaction.Dtos;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.SavedTransaction.Queries.GetPending
{
    // Active saved transactions with a due day that are not recorded in the month yet. A month counts as recorded
    // when a row of that month was added from the saved transaction, or (rows added before the link existed) has
    // the same type, category and description. Months before the saved transaction was created are never pending.
    public class GetPendingSavedTransactionQueryHandler(
        ILogger<GetPendingSavedTransactionQueryHandler> logger,
        IMapper mapper,
        ISavedTransactionRepository repository,
        ILedgerTransactionRepository ledgerRepository) : IRequestHandler<GetPendingSavedTransactionQuery, IEnumerable<PendingSavedTransactionDto>>
    {
        public async Task<IEnumerable<PendingSavedTransactionDto>> Handle(GetPendingSavedTransactionQuery request, CancellationToken cancellationToken)
        {
            var first = new DateOnly(request.Year, request.Month, 1);
            var last = first.AddMonths(1).AddDays(-1);
            var today = DateOnly.FromDateTime(DateTime.Today);

            var saved = (await repository.GetAllAsync(request.TransactionType, true))
                .Where(x => x.DueDay != null && new DateOnly(x.DateCreated.Year, x.DateCreated.Month, 1) <= first)
                .ToList();
            if (saved.Count == 0) return [];

            var rows = (await ledgerRepository.GetForPeriodAsync(first, last)).ToList();

            return saved
                .Where(s => !rows.Any(r => r.SavedTransactionId == s.SavedTransactionId ||
                                           (r.SavedTransactionId == null &&
                                            r.TransactionType == s.TransactionType &&
                                            r.TransactionCategoryId == s.TransactionCategoryId &&
                                            string.Equals(r.Description.Trim(), (string.IsNullOrWhiteSpace(s.Description) ? s.Name : s.Description).Trim(), StringComparison.OrdinalIgnoreCase))))
                .Select(s =>
                {
                    var dueDate = new DateOnly(request.Year, request.Month, Math.Min(s.DueDay!.Value, last.Day));
                    return new PendingSavedTransactionDto
                    {
                        SavedTransaction = mapper.Map<SavedTransactionDto>(s),
                        DueDate = dueDate,
                        IsOverdue = dueDate < today
                    };
                })
                .OrderBy(x => x.DueDate)
                .ThenBy(x => x.SavedTransaction.Name)
                .ToList();
        }
    }
}
