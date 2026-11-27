using FluentValidation;

namespace FinancialSuite.Application.CreditCardInstallmentPlan.Commands.Create
{
    public class CreateCreditCardInstallmentPlanCommandValidator : AbstractValidator<CreateCreditCardInstallmentPlanCommand>
    {
        public CreateCreditCardInstallmentPlanCommandValidator()
        {
            Include(new CreditCardInstallmentPlanFieldsValidator());
        }
    }
}
