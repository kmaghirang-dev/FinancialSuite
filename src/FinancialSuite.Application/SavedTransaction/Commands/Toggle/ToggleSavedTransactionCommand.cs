using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.SavedTransaction.Commands.Toggle
{
    // Inactive saved transactions are kept but not offered in the Money In / Money Out form.
    public class ToggleSavedTransactionCommand : IRequest
    {
        public Guid SavedTransactionId { get; set; }
        public bool IsActive { get; set; }
    }

    public class ToggleSavedTransactionCommandHandler(
        ILogger<ToggleSavedTransactionCommandHandler> logger,
        IUserContext userContext,
        ISavedTransactionRepository repository) : IRequestHandler<ToggleSavedTransactionCommand>
    {
        public async Task Handle(ToggleSavedTransactionCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;

            var id = request.SavedTransactionId;
            var data = await repository.GetByIdAsync(id) ??
                       throw new NotFoundException(nameof(Domain.Entities.SavedTransaction), id.ToString());

            data.IsActive = request.IsActive;
            data.UpdatedBy = currentUser.UserName;
            data.DateUpdated = DateTime.Now;

            await repository.SaveChanges();
        }
    }
}
