using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Loan.Calculations;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LoanAdvanceAdjustment.Commands.Update
{
    public class UpdateLoanAdvanceAdjustmentCommandHandler(
        ILogger<UpdateLoanAdvanceAdjustmentCommandHandler> logger,
        IMapper mapper,
        IUserContext userContext,
        ILoanRepository repository) : IRequestHandler<UpdateLoanAdvanceAdjustmentCommand>
    {
        public async Task Handle(UpdateLoanAdvanceAdjustmentCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;
            var id = request.LoanAdvanceAdjustmentId;
            var existing = await repository.GetAdvanceAdjustmentAsync(id) ??
                           throw new NotFoundException(nameof(Domain.Entities.LoanAdvanceAdjustment), id.ToString());

            await repository.InLoanTransactionAsync(existing.LoanId, async () =>
            {
                var loan = await repository.GetWithHistoryAsync(existing.LoanId) ??
                           throw new NotFoundException(nameof(Domain.Entities.Loan), existing.LoanId.ToString());
                var data = loan.AdvanceAdjustments.FirstOrDefault(x => x.LoanAdvanceAdjustmentId == id) ??
                           throw new NotFoundException(nameof(Domain.Entities.LoanAdvanceAdjustment), id.ToString());

                mapper.Map(request, data);
                data.UpdatedBy = currentUser.UserName;

                var created = LoanAllocator.Recalculate(loan, DateOnly.FromDateTime(DateTime.Today), currentUser.UserName);
                created.ForEach(repository.AddAdvanceDeduction);

                await repository.SaveChanges();
            });
        }
    }
}
