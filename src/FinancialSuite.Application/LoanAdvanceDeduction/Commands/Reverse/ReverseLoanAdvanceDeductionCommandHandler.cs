using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Loan.Calculations;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LoanAdvanceDeduction.Commands.Reverse
{
    public class ReverseLoanAdvanceDeductionCommandHandler(
        ILogger<ReverseLoanAdvanceDeductionCommandHandler> logger,
        IUserContext userContext,
        ILoanRepository repository) : IRequestHandler<ReverseLoanAdvanceDeductionCommand>
    {
        public async Task Handle(ReverseLoanAdvanceDeductionCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;
            var id = request.LoanAdvanceDeductionId;
            var existing = await repository.GetAdvanceDeductionAsync(id) ??
                           throw new NotFoundException(nameof(Domain.Entities.LoanAdvanceDeduction), id.ToString());

            await repository.InLoanTransactionAsync(existing.LoanId, async () =>
            {
                var loan = await repository.GetWithHistoryAsync(existing.LoanId) ??
                           throw new NotFoundException(nameof(Domain.Entities.Loan), existing.LoanId.ToString());
                var data = loan.AdvanceDeductions.FirstOrDefault(x => x.LoanAdvanceDeductionId == id) ??
                           throw new NotFoundException(nameof(Domain.Entities.LoanAdvanceDeduction), id.ToString());

                if (data.IsReversed)
                    throw new ConflictException("This advance deduction has already been reversed.");

                data.IsReversed = true;
                data.ReversedDate = DateTime.Now;
                data.ReversalReason = (request.Reason ?? string.Empty).Trim();
                data.UpdatedBy = currentUser.UserName;
                data.DateUpdated = DateTime.Now;

                LoanAllocator.Recalculate(loan, DateOnly.FromDateTime(DateTime.Today), currentUser.UserName)
                    .ForEach(repository.AddAdvanceDeduction);

                await repository.SaveChanges();
            });
        }
    }
}
