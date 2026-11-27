using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Loan.Calculations;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.Loan.Commands.Update
{
    public class UpdateLoanCommandHandler(
        ILogger<UpdateLoanCommandHandler> logger,
        IMapper mapper,
        IUserContext userContext,
        ILoanRepository repository) : IRequestHandler<UpdateLoanCommand>
    {
        public async Task Handle(UpdateLoanCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;
            var id = request.LoanId;

            await repository.InLoanTransactionAsync(id, async () =>
            {
                var data = await repository.GetWithHistoryAsync(id) ??
                           throw new NotFoundException(nameof(Domain.Entities.Loan), id.ToString());

                if (data.LoanTypeId != request.LoanTypeId)
                    data.LoanType = await LoanTypeLookup.GetAsync(repository, request.LoanTypeId);

                var terms = LoanTypeLookup.ResolveTerms(request);

                mapper.Map(request, data);
                data.TotalAmount = terms.TotalAmount;
                data.MonthlyAmortization = terms.MonthlyAmortization;
                data.TermMonths = terms.TermMonths;
                data.TermUnit = terms.TermUnit;
                data.Status = request.Status == LoanStatuses.Inactive ? LoanStatuses.Inactive : LoanStatuses.Active;
                data.UpdatedBy = currentUser.UserName;

                // New terms change every month's requirement, so payments are re-split; this fails with a conflict
                // when advance already used no longer fits (those deductions have to be reversed first).
                var created = LoanAllocator.Recalculate(data, DateOnly.FromDateTime(DateTime.Today), currentUser.UserName);
                created.ForEach(repository.AddAdvanceDeduction);

                await repository.SaveChanges();
            });
        }
    }
}
