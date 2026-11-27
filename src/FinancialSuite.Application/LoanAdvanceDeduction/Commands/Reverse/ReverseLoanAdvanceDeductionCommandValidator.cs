using FluentValidation;

namespace FinancialSuite.Application.LoanAdvanceDeduction.Commands.Reverse
{
    public class ReverseLoanAdvanceDeductionCommandValidator : AbstractValidator<ReverseLoanAdvanceDeductionCommand>
    {
        public ReverseLoanAdvanceDeductionCommandValidator()
        {
            RuleFor(x => x.Reason).MaximumLength(500);
        }
    }
}
