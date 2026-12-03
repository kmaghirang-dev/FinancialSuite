using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.LedgerTransaction.Calculations;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LedgerTransaction.Commands.Update
{
    // A generated row can be edited (e.g. the actual electricity amount); the recurring payment itself is not changed.
    public class UpdateLedgerTransactionCommandHandler(
        ILogger<UpdateLedgerTransactionCommandHandler> logger,
        IMapper mapper,
        IUserContext userContext,
        ILedgerTransactionRepository repository,
        IScheduledPaymentRepository scheduledPaymentRepository) : IRequestHandler<UpdateLedgerTransactionCommand>
    {
        public async Task Handle(UpdateLedgerTransactionCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;

            var id = request.LedgerTransactionId;
            var data = await repository.GetByIdAsync(id) ??
                       throw new NotFoundException(nameof(Domain.Entities.LedgerTransaction), id.ToString());
            if (data.LoanPaymentId != null) throw new ConflictException(LedgerCategories.LoanRowMessage);
            if (data.LedgerInstallmentId != null) throw new ConflictException(LedgerInstallment.Commands.LedgerInstallmentRules.RowMessage);

            var category = await LedgerLookup.GetCategoryAsync(repository, request.TransactionCategoryId, request.TransactionType);
            var paymentMethod = await LedgerLookup.GetPaymentMethodAsync(repository, request.PaymentMethodId, request.TransactionType);
            await LedgerLookup.CheckExternalReferenceAsync(repository, request.ExternalReference, id);

            Domain.Entities.ScheduledPayment? schedule = null;
            if (request.ScheduledPaymentId is { } scheduledPaymentId)
            {
                schedule = await scheduledPaymentRepository.GetByIdAsync(scheduledPaymentId) ??
                           throw new NotFoundException(nameof(Domain.Entities.ScheduledPayment), scheduledPaymentId.ToString());
                if (schedule.TransactionType != request.TransactionType)
                    throw new ConflictException("A transaction can only be linked to a recurring payment of the same type.");
            }

            // Moving the row to another recurring payment (or unlinking it) drops its billing date.
            if (data.ScheduledPaymentId != request.ScheduledPaymentId) data.ScheduledPeriodDate = null;

            mapper.Map(request, data);
            data.TransactionCategory = category;
            data.PaymentMethod = paymentMethod;
            data.ScheduledPayment = schedule;
            data.UpdatedBy = currentUser.UserName;

            await repository.SaveChanges();
        }
    }
}
