using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.SavedTransaction.Commands.Create
{
    public class CreateSavedTransactionCommandHandler(
        ILogger<CreateSavedTransactionCommandHandler> logger,
        IMapper mapper,
        IUserContext userContext,
        ISavedTransactionRepository repository,
        ILedgerTransactionRepository ledgerRepository) : IRequestHandler<CreateSavedTransactionCommand, Guid>
    {
        public async Task<Guid> Handle(CreateSavedTransactionCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;

            await SavedTransactionRules.CheckAsync(request, repository, ledgerRepository, null);

            var data = mapper.Map<Domain.Entities.SavedTransaction>(request);
            data.CreatedBy = currentUser.UserName;
            data.UpdatedBy = currentUser.UserName;

            return await repository.CreateAsync(data);
        }
    }
}
