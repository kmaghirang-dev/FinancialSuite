using MediatR;
using FinancialSuite.Application.Loan.Dtos;

namespace FinancialSuite.Application.Loan.Queries.GetOverview
{
    public class GetLoanOverviewQuery : IRequest<LoanOverviewDto>
    {
        // "yyyy-MM": the calendar month whose dues are combined across loans. Defaults to the current month.
        public string? Month { get; set; }
        // Archived loans are listed (but not counted in the totals) when true.
        public bool IncludeArchived { get; set; }
    }
}
