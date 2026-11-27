using MediatR;
using FinancialSuite.Application.LoanAdvanceAdjustment.Dtos;

namespace FinancialSuite.Application.LoanAdvanceAdjustment.Queries.GetById
{
    public class GetByIdLoanAdvanceAdjustmentQuery(Guid id) : IRequest<LoanAdvanceAdjustmentDto>
    {
        public Guid Id { get; } = id;
    }
}
