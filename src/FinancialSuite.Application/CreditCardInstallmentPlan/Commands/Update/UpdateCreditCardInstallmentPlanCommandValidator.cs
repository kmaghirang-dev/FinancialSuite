using FluentValidation;

namespace FinancialSuite.Application.CreditCardInstallmentPlan.Commands.Update
{
    public class UpdateCreditCardInstallmentPlanCommandValidator : AbstractValidator<UpdateCreditCardInstallmentPlanCommand>
    {
        public UpdateCreditCardInstallmentPlanCommandValidator()
        {
            Include(new CreditCardInstallmentPlanFieldsValidator());
        }
    }
}
