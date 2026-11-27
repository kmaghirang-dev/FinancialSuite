using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Loan.Calculations;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LoanPayment.Commands.Update
{
    public class UpdateLoanPaymentCommandHandler(
        ILogger<UpdateLoanPaymentCommandHandler> logger,
        IMapper mapper,
        IUserContext userContext,
        ILoanRepository repository,
        ILedgerTransactionRepository ledgerRepository) : IRequestHandler<UpdateLoanPaymentCommand>
    {
        public async Task Handle(UpdateLoanPaymentCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;
            var id = request.LoanPaymentId;
            var existing = await repository.GetPaymentAsync(id) ??
                           throw new NotFoundException(nameof(Domain.Entities.LoanPayment), id.ToString());

            await repository.InLoanTransactionAsync(existing.LoanId, async () =>
            {
                var loan = await repository.GetWithHistoryAsync(existing.LoanId) ??
                           throw new NotFoundException(nameof(Domain.Entities.Loan), existing.LoanId.ToString());
                var data = loan.Payments.FirstOrDefault(x => x.LoanPaymentId == id) ??
                           throw new NotFoundException(nameof(Domain.Entities.LoanPayment), id.ToString());

                mapper.Map(request, data);
                data.UpdatedBy = currentUser.UserName;

                // Fails with a conflict when the advance would go below zero (already used for other months or withdrawn).
                var created = LoanAllocator.Recalculate(loan, DateOnly.FromDateTime(DateTime.Today), currentUser.UserName);
                created.ForEach(repository.AddAdvanceDeduction);

                // The cash paid is mirrored as a Money Out row (saved together with the payment).
                await LoanPaymentLedger.SyncAsync(ledgerRepository, data, loan, currentUser.UserName);

                await repository.SaveChanges();
            });
        }
    }
}
