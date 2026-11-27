using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.CreditCardInstallmentPlan.Commands.Delete
{
    public class DeleteCreditCardInstallmentPlanCommandHandler(
        ILogger<DeleteCreditCardInstallmentPlanCommandHandler> logger,
        ICreditCardInstallmentPlanRepository repository) : IRequestHandler<DeleteCreditCardInstallmentPlanCommand>
    {
        public async Task Handle(DeleteCreditCardInstallmentPlanCommand request, CancellationToken cancellationToken)
        {
            var id = request.Id;
            var data = await repository.GetByIdAsync(id) ??
                       throw new NotFoundException(nameof(Domain.Entities.CreditCardInstallmentPlan), id.ToString());

            await repository.DeleteAsync(data);
        }
    }
}
