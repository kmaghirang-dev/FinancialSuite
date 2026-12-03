using FluentValidation;
using MediatR;
using FinancialSuite.Application.SavedTransaction.Dtos;

namespace FinancialSuite.Application.SavedTransaction.Queries.GetPending
{
    public class GetPendingSavedTransactionQuery : IRequest<IEnumerable<PendingSavedTransactionDto>>
    {
        public int Year { get; set; }
        public int Month { get; set; }
        // Income / Expense; null = both.
        public string? TransactionType { get; set; }
    }

    public class GetPendingSavedTransactionQueryValidator : AbstractValidator<GetPendingSavedTransactionQuery>
    {
        public GetPendingSavedTransactionQueryValidator()
        {
            RuleFor(x => x.Year).InclusiveBetween(2000, 2100);
            RuleFor(x => x.Month).InclusiveBetween(1, 12);
        }
    }
}
