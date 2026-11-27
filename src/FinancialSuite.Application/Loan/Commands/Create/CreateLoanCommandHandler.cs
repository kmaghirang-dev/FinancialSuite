using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.Loan.Commands.Create
{
    public class CreateLoanCommandHandler(
        ILogger<CreateLoanCommandHandler> logger,
        IMapper mapper,
        IUserContext userContext,
        ILoanRepository repository) : IRequestHandler<CreateLoanCommand, Guid>
    {
        public async Task<Guid> Handle(CreateLoanCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;

            await LoanTypeLookup.GetAsync(repository, request.LoanTypeId);
            var terms = LoanTypeLookup.ResolveTerms(request);

            var data = mapper.Map<Domain.Entities.Loan>(request);
            data.TotalAmount = terms.TotalAmount;
            data.MonthlyAmortization = terms.MonthlyAmortization;
            data.TermMonths = terms.TermMonths;
            data.TermUnit = terms.TermUnit;
            data.Status = LoanStatuses.Active;
            data.CreatedBy = currentUser.UserName;
            data.UpdatedBy = currentUser.UserName;

            return await repository.CreateAsync(data);
        }
    }
}
