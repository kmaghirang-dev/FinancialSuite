using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Loan.Calculations;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LoanAdvanceAdjustment.Commands.Delete
{
    public class DeleteLoanAdvanceAdjustmentCommandHandler(
        ILogger<DeleteLoanAdvanceAdjustmentCommandHandler> logger,
        IUserContext userContext,
        ILoanRepository repository) : IRequestHandler<DeleteLoanAdvanceAdjustmentCommand>
    {
        public async Task Handle(DeleteLoanAdvanceAdjustmentCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;
            var id = request.Id;
            var existing = await repository.GetAdvanceAdjustmentAsync(id) ??
                           throw new NotFoundException(nameof(Domain.Entities.LoanAdvanceAdjustment), id.ToString());

            await repository.InLoanTransactionAsync(existing.LoanId, async () =>
            {
                var loan = await repository.GetWithHistoryAsync(existing.LoanId) ??
                           throw new NotFoundException(nameof(Domain.Entities.Loan), existing.LoanId.ToString());
                var data = loan.AdvanceAdjustments.FirstOrDefault(x => x.LoanAdvanceAdjustmentId == id) ??
                           throw new NotFoundException(nameof(Domain.Entities.LoanAdvanceAdjustment), id.ToString());

                loan.AdvanceAdjustments.Remove(data);
                repository.RemoveAdvanceAdjustment(data);

                // Deleting a deposit fails with a conflict when that money was already used or withdrawn.
                var created = LoanAllocator.Recalculate(loan, DateOnly.FromDateTime(DateTime.Today), currentUser.UserName);
                created.ForEach(repository.AddAdvanceDeduction);

                await repository.SaveChanges();
            });
        }
    }
}
