using MediatR;
using FinancialSuite.Application.LedgerTransaction.Dtos;

namespace FinancialSuite.Application.LedgerTransaction.Queries.GetOptions
{
    public class GetLedgerOptionsQuery : IRequest<LedgerOptionsDto>
    {
    }
}
