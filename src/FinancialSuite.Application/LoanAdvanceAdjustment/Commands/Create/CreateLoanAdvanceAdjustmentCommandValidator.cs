using FluentValidation;

namespace FinancialSuite.Application.LoanAdvanceAdjustment.Commands.Create
{
    public class CreateLoanAdvanceAdjustmentCommandValidator : AbstractValidator<CreateLoanAdvanceAdjustmentCommand>
    {
        public CreateLoanAdvanceAdjustmentCommandValidator()
        {
            RuleFor(x => x.LoanId).NotEmpty();
            Include(new LoanAdvanceAdjustmentFieldsValidator());
        }
    }
}
