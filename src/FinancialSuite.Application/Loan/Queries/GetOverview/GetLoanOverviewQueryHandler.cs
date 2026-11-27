using System.Globalization;
using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Loan.Calculations;
using FinancialSuite.Application.Loan.Dtos;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.Loan.Queries.GetOverview
{
    public class GetLoanOverviewQueryHandler(ILogger<GetLoanOverviewQueryHandler> logger, IMapper mapper, ILoanRepository repository) : IRequestHandler<GetLoanOverviewQuery, LoanOverviewDto>
    {
        public async Task<LoanOverviewDto> Handle(GetLoanOverviewQuery request, CancellationToken cancellationToken)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var month = string.IsNullOrEmpty(request.Month)
                ? new DateOnly(today.Year, today.Month, 1)
                : DateOnly.ParseExact(request.Month + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture);

            var loans = await repository.GetAllWithHistoryAsync(request.IncludeArchived ? null : true);
            return LoanOverviewCalculator.Build(loans, month, today, mapper);
        }
    }
}
