using FluentValidation;

namespace FinancialSuite.Application.ScheduledPayment.Commands.Create
{
    public class CreateScheduledPaymentCommandValidator : AbstractValidator<CreateScheduledPaymentCommand>
    {
        public CreateScheduledPaymentCommandValidator()
        {
            Include(new ScheduledPaymentFieldsValidator());
        }
    }
}
