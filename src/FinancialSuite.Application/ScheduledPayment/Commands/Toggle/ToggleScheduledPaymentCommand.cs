using MediatR;

namespace FinancialSuite.Application.ScheduledPayment.Commands.Toggle
{
    // IsActive = false is the soft delete (the DELETE endpoint sends it): generated rows stay in the ledger.
    public class ToggleScheduledPaymentCommand : IRequest
    {
        public Guid ScheduledPaymentId { get; set; }
        public bool IsActive { get; set; }
    }
}
