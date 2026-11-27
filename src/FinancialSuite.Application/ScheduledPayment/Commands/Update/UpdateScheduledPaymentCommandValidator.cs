using FluentValidation;

namespace FinancialSuite.Application.ScheduledPayment.Commands.Update
{
    public class UpdateScheduledPaymentCommandValidator : AbstractValidator<UpdateScheduledPaymentCommand>
    {
        public UpdateScheduledPaymentCommandValidator()
        {
            Include(new ScheduledPaymentFieldsValidator());
        }
    }
}
