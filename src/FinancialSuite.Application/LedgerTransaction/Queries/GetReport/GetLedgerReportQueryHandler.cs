using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.LedgerTransaction.Calculations;
using FinancialSuite.Application.LedgerTransaction.Dtos;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LedgerTransaction.Queries.GetReport
{
    public class GetLedgerReportQueryHandler(ILogger<GetLedgerReportQueryHandler> logger, ILedgerTransactionRepository repository) : IRequestHandler<GetLedgerReportQuery, LedgerReportDto>
    {
        public async Task<LedgerReportDto> Handle(GetLedgerReportQuery request, CancellationToken cancellationToken)
        {
            // The previous year is loaded too, for the year-on-year and January's previous-month comparison.
            var rows = await repository.GetForPeriodAsync(new DateOnly(request.Year - 1, 1, 1), new DateOnly(request.Year, 12, 31));
            return LedgerReportCalculator.Build(rows, request.Year, request.Month);
        }
    }
}
