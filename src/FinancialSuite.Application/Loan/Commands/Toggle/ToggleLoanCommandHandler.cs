using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.Loan.Commands.Toggle
{
    public class ToggleLoanCommandHandler(
        ILogger<ToggleLoanCommandHandler> logger,
        IMapper mapper,
        IUserContext userContext,
        ILoanRepository repository) : IRequestHandler<ToggleLoanCommand>
    {
        public async Task Handle(ToggleLoanCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;

            var id = request.LoanId;
            var data = await repository.GetByIdAsync(id) ??
                       throw new NotFoundException(nameof(Domain.Entities.Loan), id.ToString());

            mapper.Map(request, data);
            data.UpdatedBy = currentUser.UserName;

            await repository.SaveChanges();
        }
    }
}
