using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.LedgerTransaction.Commands;
using FinancialSuite.Application.ScheduledPayment.Calculations;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.ScheduledPayment.Commands.Create
{
    public class CreateScheduledPaymentCommandHandler(
        ILogger<CreateScheduledPaymentCommandHandler> logger,
        IMapper mapper,
        IUserContext userContext,
        IScheduledPaymentRepository repository,
        ILedgerTransactionRepository ledgerRepository) : IRequestHandler<CreateScheduledPaymentCommand, Guid>
    {
        public async Task<Guid> Handle(CreateScheduledPaymentCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;

            await LedgerLookup.GetCategoryAsync(ledgerRepository, request.CategoryId, request.CategoryDetailId, request.TransactionType);
            await LedgerLookup.GetPaymentMethodAsync(ledgerRepository, request.PaymentMethodId, request.TransactionType);

            var data = mapper.Map<Domain.Entities.ScheduledPayment>(request);
            data.CreatedBy = currentUser.UserName;
            data.UpdatedBy = currentUser.UserName;

            // Billing dates up to today are generated at once and saved together with the recurring payment.
            ScheduledPaymentSchedule.SetNextTransactionDate(data, request.NextTransactionDate);
            ScheduledPaymentSchedule.Generate(data, DateOnly.FromDateTime(DateTime.Today), currentUser.UserName);

            return await repository.CreateAsync(data);
        }
    }
}
