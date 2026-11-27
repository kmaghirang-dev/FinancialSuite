using MediatR;
using FinancialSuite.Application.Loan.Dtos;

namespace FinancialSuite.Application.Loan.Queries.GetAll
{
    public class GetAllLoanQuery : IRequest<IEnumerable<LoanDto>>
    {
        // Null returns archived loans too.
        public bool? IsActive { get; set; } = true;
    }
}
