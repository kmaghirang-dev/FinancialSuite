using FluentValidation;
using FinancialSuite.Application.Common;
using FinancialSuite.Domain.Constants;

namespace FinancialSuite.Application.LedgerTransaction.Queries.GetAllPaginated
{
    public class GetAllPaginatedLedgerTransactionQueryValidator : AbstractValidator<GetAllPaginatedLedgerTransactionQuery>
    {
        private readonly int[] allowedPageSizes = [5, 10, 15, 30, 50, 100];
        private readonly string[] sortBy =
        [
            nameof(Domain.Entities.LedgerTransaction.TransactionDate),
            nameof(Domain.Entities.LedgerTransaction.Amount),
            nameof(Domain.Entities.LedgerTransaction.Description),
            nameof(Domain.Entities.LedgerTransaction.DateCreated)
        ];
        private readonly SortDirection[] allowedSortDirections = [SortDirection.Ascending, SortDirection.Descending];

        public GetAllPaginatedLedgerTransactionQueryValidator()
        {
            RuleFor(r => r.PageNumber)
                .GreaterThanOrEqualTo(1);

            RuleFor(r => r.PageSize)
                .Must(value => allowedPageSizes.Contains(value))
                .WithMessage($"Page size must be one of the allowed values. ({string.Join(", ", allowedPageSizes)})");

            RuleFor(r => r.To)
                .Must((query, to) => query.From == null || to == null || to >= query.From)
                .WithMessage("'To' must be on or after 'From'.");

            RuleFor(r => r.TransactionType)
                .Must(value => LedgerTransactionTypes.All.Contains(value))
                .When(q => q.TransactionType != null)
                .WithMessage("'Transaction Type' must be Income or Expense.");

            RuleFor(r => r.SortBy)
                .Must(value => sortBy.Contains(value))
                .When(q => q.SortBy != null)
                .WithMessage($"Sort by must be one of the allowed values. ({string.Join(", ", sortBy)})");

            RuleFor(r => r.SortDirection)
                .Must(value => allowedSortDirections.Contains(value))
                .When(q => q.SortBy != null)
                .WithMessage($"Sort direction must be one of the allowed values. ({string.Join(", ", allowedSortDirections)})");
        }
    }
}
