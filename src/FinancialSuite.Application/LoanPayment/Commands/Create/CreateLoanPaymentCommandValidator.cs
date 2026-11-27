using FluentValidation;

namespace FinancialSuite.Application.LoanPayment.Commands.Create
{
    public class CreateLoanPaymentCommandValidator : AbstractValidator<CreateLoanPaymentCommand>
    {
        public CreateLoanPaymentCommandValidator()
        {
            RuleFor(x => x.LoanId).NotEmpty();
            Include(new LoanPaymentFieldsValidator());
        }
    }
}
