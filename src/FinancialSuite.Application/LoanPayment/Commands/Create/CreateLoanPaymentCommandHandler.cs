using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Loan.Calculations;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LoanPayment.Commands.Create
{
    public class CreateLoanPaymentCommandHandler(
        ILogger<CreateLoanPaymentCommandHandler> logger,
        IMapper mapper,
        IUserContext userContext,
        ILoanRepository repository,
        ILedgerTransactionRepository ledgerRepository) : IRequestHandler<CreateLoanPaymentCommand, Guid>
    {
        public async Task<Guid> Handle(CreateLoanPaymentCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;
            var loanId = request.LoanId;

            return await repository.InLoanTransactionAsync(loanId, async () =>
            {
                var loan = await repository.GetWithHistoryAsync(loanId) ??
                           throw new NotFoundException(nameof(Domain.Entities.Loan), loanId.ToString());
                if (!loan.IsActive)
                    throw new ConflictException("This loan is archived. Restore it before recording payments.");

                var data = mapper.Map<Domain.Entities.LoanPayment>(request);
                data.LoanPaymentId = Guid.NewGuid();
                data.PeriodNumber = request.PeriodNumber ?? LoanLedgerCalculator.NextUnpaidPeriod(loan);
                data.CreatedBy = currentUser.UserName;
                data.UpdatedBy = currentUser.UserName;

                loan.Payments.Add(data);
                repository.AddPayment(data);

                // Splits the payment into applied and advance, then lets the advance cover due months (auto-deduct types).
                var created = LoanAllocator.Recalculate(loan, DateOnly.FromDateTime(DateTime.Today), currentUser.UserName);
                created.ForEach(repository.AddAdvanceDeduction);

                // The cash paid is mirrored as a Money Out row (saved together with the payment).
                await LoanPaymentLedger.SyncAsync(ledgerRepository, data, loan, currentUser.UserName);

                await repository.SaveChanges();
                return data.LoanPaymentId;
            });
        }
    }
}
