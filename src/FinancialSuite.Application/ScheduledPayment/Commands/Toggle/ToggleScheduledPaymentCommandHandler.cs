using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.ScheduledPayment.Commands.Toggle
{
    public class ToggleScheduledPaymentCommandHandler(
        ILogger<ToggleScheduledPaymentCommandHandler> logger,
        IMapper mapper,
        IUserContext userContext,
        IScheduledPaymentRepository repository) : IRequestHandler<ToggleScheduledPaymentCommand>
    {
        public async Task Handle(ToggleScheduledPaymentCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;

            var id = request.ScheduledPaymentId;
            var data = await repository.GetByIdAsync(id) ??
                       throw new NotFoundException(nameof(Domain.Entities.ScheduledPayment), id.ToString());

            mapper.Map(request, data);
            data.UpdatedBy = currentUser.UserName;

            await repository.SaveChanges();
        }
    }
}
