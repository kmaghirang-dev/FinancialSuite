using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LedgerTransaction.Commands.Create
{
    // Manual rows are never linked to a billing date (ScheduledPeriodDate stays null); only the schedule generates those.
    public class CreateLedgerTransactionCommandHandler(
        ILogger<CreateLedgerTransactionCommandHandler> logger,
        IMapper mapper,
        IUserContext userContext,
        ILedgerTransactionRepository repository,
        IScheduledPaymentRepository scheduledPaymentRepository,
        ISavedTransactionRepository savedTransactionRepository) : IRequestHandler<CreateLedgerTransactionCommand, Guid>
    {
        public async Task<Guid> Handle(CreateLedgerTransactionCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;

            await LedgerLookup.GetCategoryAsync(repository, request.TransactionCategoryId, request.TransactionType);
            await LedgerLookup.GetPaymentMethodAsync(repository, request.PaymentMethodId, request.TransactionType);
            await LedgerLookup.CheckExternalReferenceAsync(repository, request.ExternalReference, null);

            if (request.ScheduledPaymentId is { } scheduledPaymentId)
            {
                var schedule = await scheduledPaymentRepository.GetByIdAsync(scheduledPaymentId) ??
                               throw new NotFoundException(nameof(Domain.Entities.ScheduledPayment), scheduledPaymentId.ToString());
                if (schedule.TransactionType != request.TransactionType)
                    throw new ConflictException("A transaction can only be linked to a recurring payment of the same type.");
            }

            if (request.SavedTransactionId is { } savedTransactionId)
            {
                var saved = await savedTransactionRepository.GetByIdAsync(savedTransactionId) ??
                            throw new NotFoundException(nameof(Domain.Entities.SavedTransaction), savedTransactionId.ToString());
                if (saved.TransactionType != request.TransactionType)
                    throw new ConflictException("A transaction can only be linked to a saved transaction of the same type.");
            }

            var data = mapper.Map<Domain.Entities.LedgerTransaction>(request);
            data.CreatedBy = currentUser.UserName;
            data.UpdatedBy = currentUser.UserName;

            return await repository.CreateAsync(data);
        }
    }
}
