using MediatR;
using FinancialSuite.Application.Loan.Dtos;

namespace FinancialSuite.Application.Loan.Queries.GetById
{
    public class GetByIdLoanQuery(Guid id) : IRequest<LoanDetailDto>
    {
        public Guid Id { get; } = id;
    }
}
