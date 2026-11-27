using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Loan.Calculations;
using FinancialSuite.Application.Loan.Dtos;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.Loan.Queries.GetAll
{
    public class GetAllLoanQueryHandler(ILogger<GetAllLoanQueryHandler> logger, IMapper mapper, ILoanRepository repository) : IRequestHandler<GetAllLoanQuery, IEnumerable<LoanDto>>
    {
        public async Task<IEnumerable<LoanDto>> Handle(GetAllLoanQuery request, CancellationToken cancellationToken)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var loans = await repository.GetAllWithHistoryAsync(request.IsActive);

            return loans.Select(loan => mapper.Map<LoanDto>(loan).WithLedger(loan, LoanLedgerCalculator.Calculate(loan, today))).ToList();
        }
    }
}
