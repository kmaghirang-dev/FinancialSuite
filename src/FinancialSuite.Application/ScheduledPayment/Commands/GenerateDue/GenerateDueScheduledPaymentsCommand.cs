using MediatR;

namespace FinancialSuite.Application.ScheduledPayment.Commands.GenerateDue
{
    // Sent by the background job (a system operation, so it covers every user's schedules): adds a ledger row for each
    // billing date that has come due, catching up on any missed while the API was down. Returns the rows created.
    public class GenerateDueScheduledPaymentsCommand : IRequest<int>
    {
    }
}
