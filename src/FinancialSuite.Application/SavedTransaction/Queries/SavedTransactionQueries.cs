using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.SavedTransaction.Dtos;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.SavedTransaction.Queries
{
    public class GetAllSavedTransactionQuery : IRequest<IEnumerable<SavedTransactionDto>>
    {
        // Income / Expense; null = both.
        public string? TransactionType { get; set; }
        // Null = active and inactive.
        public bool? IsActive { get; set; }
    }

    public class GetAllSavedTransactionQueryHandler(ILogger<GetAllSavedTransactionQueryHandler> logger, IMapper mapper, ISavedTransactionRepository repository)
        : IRequestHandler<GetAllSavedTransactionQuery, IEnumerable<SavedTransactionDto>>
    {
        public async Task<IEnumerable<SavedTransactionDto>> Handle(GetAllSavedTransactionQuery request, CancellationToken cancellationToken)
            => mapper.Map<IEnumerable<SavedTransactionDto>>(await repository.GetAllAsync(request.TransactionType, request.IsActive)).ToList();
    }

    public class GetByIdSavedTransactionQuery(Guid id) : IRequest<SavedTransactionDto>
    {
        public Guid Id { get; } = id;
    }

    public class GetByIdSavedTransactionQueryHandler(ILogger<GetByIdSavedTransactionQueryHandler> logger, IMapper mapper, ISavedTransactionRepository repository)
        : IRequestHandler<GetByIdSavedTransactionQuery, SavedTransactionDto>
    {
        public async Task<SavedTransactionDto> Handle(GetByIdSavedTransactionQuery request, CancellationToken cancellationToken)
        {
            var data = await repository.GetByIdAsync(request.Id) ??
                       throw new NotFoundException(nameof(Domain.Entities.SavedTransaction), request.Id.ToString());
            return mapper.Map<SavedTransactionDto>(data);
        }
    }
}
