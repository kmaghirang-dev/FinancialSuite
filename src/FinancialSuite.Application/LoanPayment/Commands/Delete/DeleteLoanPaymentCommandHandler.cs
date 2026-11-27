using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Loan.Calculations;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LoanPayment.Commands.Delete
{
    public class DeleteLoanPaymentCommandHandler(
        ILogger<DeleteLoanPaymentCommandHandler> logger,
        IUserContext userContext,
        ILoanRepository repository,
        ILedgerTransactionRepository ledgerRepository) : IRequestHandler<DeleteLoanPaymentCommand>
    {
        public async Task Handle(DeleteLoanPaymentCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;
            var id = request.Id;
            var existing = await repository.GetPaymentAsync(id) ??
                           throw new NotFoundException(nameof(Domain.Entities.LoanPayment), id.ToString());

            await repository.InLoanTransactionAsync(existing.LoanId, async () =>
            {
                var loan = await repository.GetWithHistoryAsync(existing.LoanId) ??
                           throw new NotFoundException(nameof(Domain.Entities.Loan), existing.LoanId.ToString());
                var data = loan.Payments.FirstOrDefault(x => x.LoanPaymentId == id) ??
                           throw new NotFoundException(nameof(Domain.Entities.LoanPayment), id.ToString());

                // Its Money Out row goes with it.
                await LoanPaymentLedger.RemoveAsync(ledgerRepository, id);

                loan.Payments.Remove(data);
                repository.RemovePayment(data);

                // Fails with a conflict when the advance this payment added is already used or withdrawn.
                var created = LoanAllocator.Recalculate(loan, DateOnly.FromDateTime(DateTime.Today), currentUser.UserName);
                created.ForEach(repository.AddAdvanceDeduction);

                await repository.SaveChanges();
            });
        }
    }
}
