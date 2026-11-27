using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Loan.Calculations;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LoanAdvanceAdjustment.Commands.Create
{
    public class CreateLoanAdvanceAdjustmentCommandHandler(
        ILogger<CreateLoanAdvanceAdjustmentCommandHandler> logger,
        IMapper mapper,
        IUserContext userContext,
        ILoanRepository repository) : IRequestHandler<CreateLoanAdvanceAdjustmentCommand, Guid>
    {
        public async Task<Guid> Handle(CreateLoanAdvanceAdjustmentCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;
            var loanId = request.LoanId;

            return await repository.InLoanTransactionAsync(loanId, async () =>
            {
                var loan = await repository.GetWithHistoryAsync(loanId) ??
                           throw new NotFoundException(nameof(Domain.Entities.Loan), loanId.ToString());
                if (!loan.IsActive)
                    throw new ConflictException("This loan is archived. Restore it before recording withdrawals or deposits.");

                var data = mapper.Map<Domain.Entities.LoanAdvanceAdjustment>(request);
                data.LoanAdvanceAdjustmentId = Guid.NewGuid();
                data.CreatedBy = currentUser.UserName;
                data.UpdatedBy = currentUser.UserName;

                loan.AdvanceAdjustments.Add(data);
                repository.AddAdvanceAdjustment(data);

                // A withdrawal larger than the advance available on its date (or still needed later) is a conflict.
                var created = LoanAllocator.Recalculate(loan, DateOnly.FromDateTime(DateTime.Today), currentUser.UserName);
                created.ForEach(repository.AddAdvanceDeduction);

                await repository.SaveChanges();
                return data.LoanAdvanceAdjustmentId;
            });
        }
    }
}
