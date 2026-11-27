using System.Globalization;
using FluentValidation;

namespace FinancialSuite.Application.Loan.Queries.GetOverview
{
    public class GetLoanOverviewQueryValidator : AbstractValidator<GetLoanOverviewQuery>
    {
        public GetLoanOverviewQueryValidator()
        {
            RuleFor(x => x.Month)
                .Must(value => DateOnly.TryParseExact(value + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                .When(x => !string.IsNullOrEmpty(x.Month))
                .WithMessage("'Month' must be in the format yyyy-MM.");
        }
    }
}
