using MediatR;

namespace FinancialSuite.Application.LoanPayment.Commands.SyncLedger
{
    // Sent by the daily job (a system operation, so it covers every user's loans): makes sure every loan payment has its
    // Money Out row and that the row matches the payment (e.g. after the loan's name or payment method changed).
    // Returns the number of rows added or updated.
    public class SyncLoanPaymentLedgerCommand : IRequest<int>
    {
    }
}
