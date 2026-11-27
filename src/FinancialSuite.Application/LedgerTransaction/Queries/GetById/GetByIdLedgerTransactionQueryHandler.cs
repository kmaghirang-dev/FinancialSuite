using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.LedgerTransaction.Dtos;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LedgerTransaction.Queries.GetById
{
    public class GetByIdLedgerTransactionQueryHandler(ILogger<GetByIdLedgerTransactionQueryHandler> logger, IMapper mapper, ILedgerTransactionRepository repository) : IRequestHandler<GetByIdLedgerTransactionQuery, LedgerTransactionDto>
    {
        public async Task<LedgerTransactionDto> Handle(GetByIdLedgerTransactionQuery request, CancellationToken cancellationToken)
        {
            var id = request.Id;
            var data = await repository.GetByIdAsync(id) ??
                       throw new NotFoundException(nameof(Domain.Entities.LedgerTransaction), id.ToString());

            return mapper.Map<LedgerTransactionDto>(data);
        }
    }
}
