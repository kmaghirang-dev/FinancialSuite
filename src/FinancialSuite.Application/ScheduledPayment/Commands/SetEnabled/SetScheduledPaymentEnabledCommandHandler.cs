using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.ScheduledPayment.Calculations;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.ScheduledPayment.Commands.SetEnabled
{
    public class SetScheduledPaymentEnabledCommandHandler(
        ILogger<SetScheduledPaymentEnabledCommandHandler> logger,
        IUserContext userContext,
        IScheduledPaymentRepository repository) : IRequestHandler<SetScheduledPaymentEnabledCommand>
    {
        public async Task Handle(SetScheduledPaymentEnabledCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;
            var id = request.ScheduledPaymentId;
            var today = DateOnly.FromDateTime(DateTime.Today);

            await repository.InScheduleTransactionAsync(id, async () =>
            {
                var data = await repository.GetWithTransactionsAsync(id) ??
                           throw new NotFoundException(nameof(Domain.Entities.ScheduledPayment), id.ToString());

                if (data.IsEnabled == request.IsEnabled) return true;

                data.IsEnabled = request.IsEnabled;
                data.DateUpdated = DateTime.Now;
                data.UpdatedBy = currentUser.UserName;

                if (request.IsEnabled)
                {
                    ScheduledPaymentSchedule.ResumeFrom(data, today);
                    var created = ScheduledPaymentSchedule.Generate(data, today, currentUser.UserName);
                    created.ForEach(repository.AddTransaction);
                }

                await repository.SaveChanges();
                return true;
            });
        }
    }
}
