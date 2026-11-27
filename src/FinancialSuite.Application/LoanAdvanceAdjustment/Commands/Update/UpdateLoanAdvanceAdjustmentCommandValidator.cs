using FluentValidation;

namespace FinancialSuite.Application.LoanAdvanceAdjustment.Commands.Update
{
    public class UpdateLoanAdvanceAdjustmentCommandValidator : AbstractValidator<UpdateLoanAdvanceAdjustmentCommand>
    {
        public UpdateLoanAdvanceAdjustmentCommandValidator()
        {
            Include(new LoanAdvanceAdjustmentFieldsValidator());
        }
    }
}
