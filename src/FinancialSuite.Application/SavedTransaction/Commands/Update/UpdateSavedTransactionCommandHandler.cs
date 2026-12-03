using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.SavedTransaction.Commands.Update
{
    // Changing a saved transaction never changes transactions made from it.
    public class UpdateSavedTransactionCommandHandler(
        ILogger<UpdateSavedTransactionCommandHandler> logger,
        IMapper mapper,
        IUserContext userContext,
        ISavedTransactionRepository repository,
        ILedgerTransactionRepository ledgerRepository) : IRequestHandler<UpdateSavedTransactionCommand>
    {
        public async Task Handle(UpdateSavedTransactionCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;

            var id = request.SavedTransactionId;
            var data = await repository.GetByIdAsync(id) ??
                       throw new NotFoundException(nameof(Domain.Entities.SavedTransaction), id.ToString());

            var (category, paymentMethod) = await SavedTransactionRules.CheckAsync(request, repository, ledgerRepository, id);

            mapper.Map(request, data);
            data.TransactionCategory = category;
            data.PaymentMethod = paymentMethod;
            data.UpdatedBy = currentUser.UserName;

            await repository.SaveChanges();
        }
    }
}
