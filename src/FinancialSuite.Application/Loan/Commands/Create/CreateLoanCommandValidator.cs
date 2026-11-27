using FluentValidation;

namespace FinancialSuite.Application.Loan.Commands.Create
{
    public class CreateLoanCommandValidator : AbstractValidator<CreateLoanCommand>
    {
        public CreateLoanCommandValidator()
        {
            Include(new LoanFieldsValidator());
        }
    }
}
