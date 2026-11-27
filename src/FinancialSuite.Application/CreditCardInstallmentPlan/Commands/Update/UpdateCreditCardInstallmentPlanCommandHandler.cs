using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.CreditCardInstallmentPlan.Commands.Update
{
    // Period figures are derived from the plan whenever they are read, so an edit needs no other update.
    public class UpdateCreditCardInstallmentPlanCommandHandler(
        ILogger<UpdateCreditCardInstallmentPlanCommandHandler> logger,
        IMapper mapper,
        IUserContext userContext,
        ICreditCardInstallmentPlanRepository repository,
        ICreditCardRepository cardRepository) : IRequestHandler<UpdateCreditCardInstallmentPlanCommand>
    {
        public async Task Handle(UpdateCreditCardInstallmentPlanCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;

            var id = request.CreditCardInstallmentPlanId;
            var data = await repository.GetByIdAsync(id) ??
                       throw new NotFoundException(nameof(Domain.Entities.CreditCardInstallmentPlan), id.ToString());

            var card = await cardRepository.GetByIdAsync(request.CreditCardId) ??
                       throw new NotFoundException(nameof(Domain.Entities.CreditCard), request.CreditCardId.ToString());

            mapper.Map(request, data);
            data.CreditCard = card;
            data.UpdatedBy = currentUser.UserName;

            await repository.SaveChanges();
        }
    }
}
