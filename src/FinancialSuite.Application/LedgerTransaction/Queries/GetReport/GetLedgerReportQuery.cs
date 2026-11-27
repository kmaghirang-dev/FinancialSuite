using MediatR;
using FinancialSuite.Application.LedgerTransaction.Dtos;

namespace FinancialSuite.Application.LedgerTransaction.Queries.GetReport
{
    public class GetLedgerReportQuery : IRequest<LedgerReportDto>
    {
        public int Year { get; set; }
        // Leave empty for the yearly report.
        public int? Month { get; set; }
    }
}
