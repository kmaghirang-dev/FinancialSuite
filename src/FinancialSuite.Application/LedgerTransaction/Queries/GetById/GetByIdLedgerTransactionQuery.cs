using MediatR;
using FinancialSuite.Application.LedgerTransaction.Dtos;

namespace FinancialSuite.Application.LedgerTransaction.Queries.GetById
{
    public class GetByIdLedgerTransactionQuery(Guid id) : IRequest<LedgerTransactionDto>
    {
        public Guid Id { get; } = id;
    }
}
