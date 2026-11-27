using MediatR;

namespace FinancialSuite.Application.ScheduledPayment.Commands.SetEnabled
{
    // Recurring ON/OFF. OFF stops future generation and keeps every generated row. ON resumes at the next billing
    // date from today; the periods while it was OFF are not filled in.
    public class SetScheduledPaymentEnabledCommand : IRequest
    {
        public Guid ScheduledPaymentId { get; set; }
        public bool IsEnabled { get; set; }
    }
}
