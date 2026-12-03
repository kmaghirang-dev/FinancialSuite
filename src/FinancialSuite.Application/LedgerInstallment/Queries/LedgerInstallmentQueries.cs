using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.LedgerInstallment.Dtos;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LedgerInstallment.Queries
{
    public class GetAllLedgerInstallmentQuery : IRequest<IEnumerable<LedgerInstallmentDto>>
    {
        // Income / Expense; null = both.
        public string? TransactionType { get; set; }
    }

    public class GetAllLedgerInstallmentQueryHandler(ILogger<GetAllLedgerInstallmentQueryHandler> logger, IMapper mapper, ILedgerInstallmentRepository repository)
        : IRequestHandler<GetAllLedgerInstallmentQuery, IEnumerable<LedgerInstallmentDto>>
    {
        public async Task<IEnumerable<LedgerInstallmentDto>> Handle(GetAllLedgerInstallmentQuery request, CancellationToken cancellationToken)
            => mapper.Map<IEnumerable<LedgerInstallmentDto>>(await repository.GetAllAsync(request.TransactionType)).ToList();
    }

    public class GetByIdLedgerInstallmentQuery(Guid id) : IRequest<LedgerInstallmentDto>
    {
        public Guid Id { get; } = id;
    }

    public class GetByIdLedgerInstallmentQueryHandler(ILogger<GetByIdLedgerInstallmentQueryHandler> logger, IMapper mapper, ILedgerInstallmentRepository repository)
        : IRequestHandler<GetByIdLedgerInstallmentQuery, LedgerInstallmentDto>
    {
        public async Task<LedgerInstallmentDto> Handle(GetByIdLedgerInstallmentQuery request, CancellationToken cancellationToken)
        {
            var data = await repository.GetByIdAsync(request.Id) ??
                       throw new NotFoundException(nameof(Domain.Entities.LedgerInstallment), request.Id.ToString());
            return mapper.Map<LedgerInstallmentDto>(data);
        }
    }
}
