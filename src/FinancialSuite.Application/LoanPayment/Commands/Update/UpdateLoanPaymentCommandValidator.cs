using FluentValidation;

namespace FinancialSuite.Application.LoanPayment.Commands.Update
{
    public class UpdateLoanPaymentCommandValidator : AbstractValidator<UpdateLoanPaymentCommand>
    {
        public UpdateLoanPaymentCommandValidator()
        {
            Include(new LoanPaymentFieldsValidator());
            RuleFor(x => x.PeriodNumber).NotNull();
        }
    }
}
