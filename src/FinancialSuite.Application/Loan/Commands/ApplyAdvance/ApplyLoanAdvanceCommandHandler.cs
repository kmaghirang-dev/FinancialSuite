using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Loan.Calculations;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.Loan.Commands.ApplyAdvance
{
    public class ApplyLoanAdvanceCommandHandler(
        ILogger<ApplyLoanAdvanceCommandHandler> logger,
        IUserContext userContext,
        ILoanRepository repository) : IRequestHandler<ApplyLoanAdvanceCommand, int>
    {
        public async Task<int> Handle(ApplyLoanAdvanceCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;
            var id = request.LoanId;

            return await repository.InLoanTransactionAsync(id, async () =>
            {
                var data = await repository.GetWithHistoryAsync(id) ??
                           throw new NotFoundException(nameof(Domain.Entities.Loan), id.ToString());

                var created = LoanAllocator.Recalculate(data, DateOnly.FromDateTime(DateTime.Today), currentUser.UserName, forceApplyAdvance: true);
                created.ForEach(repository.AddAdvanceDeduction);
                if (created.Count > 0) data.UpdatedBy = currentUser.UserName;

                await repository.SaveChanges();
                return created.Count;
            });
        }
    }
}
