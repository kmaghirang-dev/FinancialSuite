using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.SavedTransaction.Commands.Delete
{
    // Saved transactions are only templates, so deleting one removes nothing else; rows added from it lose the link.
    public class DeleteSavedTransactionCommand(Guid id) : IRequest
    {
        public Guid Id { get; } = id;
    }

    public class DeleteSavedTransactionCommandHandler(
        ILogger<DeleteSavedTransactionCommandHandler> logger,
        ISavedTransactionRepository repository) : IRequestHandler<DeleteSavedTransactionCommand>
    {
        public async Task Handle(DeleteSavedTransactionCommand request, CancellationToken cancellationToken)
        {
            var data = await repository.GetByIdAsync(request.Id) ??
                       throw new NotFoundException(nameof(Domain.Entities.SavedTransaction), request.Id.ToString());

            await repository.DeleteAsync(data);
        }
    }
}
