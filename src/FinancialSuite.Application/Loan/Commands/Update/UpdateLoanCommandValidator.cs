using FluentValidation;
using FinancialSuite.Domain.Constants;

namespace FinancialSuite.Application.Loan.Commands.Update
{
    public class UpdateLoanCommandValidator : AbstractValidator<UpdateLoanCommand>
    {
        public UpdateLoanCommandValidator()
        {
            Include(new LoanFieldsValidator());

            RuleFor(x => x.Status)
                .Must(value => LoanStatuses.All.Contains(value))
                .WithMessage("'Status' must be Active, FullyPaid or Inactive.");
        }
    }
}
