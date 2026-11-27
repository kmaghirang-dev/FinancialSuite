using MediatR;
using FinancialSuite.Application.LoanPayment.Dtos;

namespace FinancialSuite.Application.LoanPayment.Queries.GetById
{
    public class GetByIdLoanPaymentQuery(Guid id) : IRequest<LoanPaymentDto>
    {
        public Guid Id { get; } = id;
    }
}
