using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.CreditCardInstallmentPlan.Commands.Create
{
    // A plan only reclassifies debt; every period figure it affects is derived when the ledger is read.
    public class CreateCreditCardInstallmentPlanCommandHandler(
        ILogger<CreateCreditCardInstallmentPlanCommandHandler> logger,
        IMapper mapper,
        IUserContext userContext,
        ICreditCardInstallmentPlanRepository repository,
        ICreditCardRepository cardRepository) : IRequestHandler<CreateCreditCardInstallmentPlanCommand, Guid>
    {
        public async Task<Guid> Handle(CreateCreditCardInstallmentPlanCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;

            _ = await cardRepository.GetByIdAsync(request.CreditCardId) ??
                       throw new NotFoundException(nameof(Domain.Entities.CreditCard), request.CreditCardId.ToString());

            var data = mapper.Map<Domain.Entities.CreditCardInstallmentPlan>(request);
            data.CreatedBy = currentUser.UserName;
            data.UpdatedBy = currentUser.UserName;

            return await repository.CreateAsync(data);
        }
    }
}
