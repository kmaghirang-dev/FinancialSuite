using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.LedgerTransaction.Commands;
using FinancialSuite.Application.ScheduledPayment.Calculations;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.ScheduledPayment.Commands.Update
{
    public class UpdateScheduledPaymentCommandHandler(
        ILogger<UpdateScheduledPaymentCommandHandler> logger,
        IMapper mapper,
        IUserContext userContext,
        IScheduledPaymentRepository repository,
        ILedgerTransactionRepository ledgerRepository) : IRequestHandler<UpdateScheduledPaymentCommand>
    {
        public async Task Handle(UpdateScheduledPaymentCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;
            var id = request.ScheduledPaymentId;

            var (category, subcategory) = await LedgerLookup.GetCategoryAsync(ledgerRepository, request.CategoryId, request.CategoryDetailId, request.TransactionType);
            var paymentMethod = await LedgerLookup.GetPaymentMethodAsync(ledgerRepository, request.PaymentMethodId, request.TransactionType);

            await repository.InScheduleTransactionAsync(id, async () =>
            {
                var data = await repository.GetWithTransactionsAsync(id) ??
                           throw new NotFoundException(nameof(Domain.Entities.ScheduledPayment), id.ToString());

                mapper.Map(request, data);
                data.Category = category;
                data.CategoryDetail = subcategory;
                data.PaymentMethod = paymentMethod;
                data.UpdatedBy = currentUser.UserName;

                ScheduledPaymentSchedule.SetNextTransactionDate(data, request.NextTransactionDate);
                var created = ScheduledPaymentSchedule.Generate(data, DateOnly.FromDateTime(DateTime.Today), currentUser.UserName);
                created.ForEach(repository.AddTransaction);

                await repository.SaveChanges();
                return true;
            });
        }
    }
}
