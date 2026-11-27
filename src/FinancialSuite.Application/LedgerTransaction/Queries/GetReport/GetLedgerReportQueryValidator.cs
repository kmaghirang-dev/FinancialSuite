using FluentValidation;

namespace FinancialSuite.Application.LedgerTransaction.Queries.GetReport
{
    public class GetLedgerReportQueryValidator : AbstractValidator<GetLedgerReportQuery>
    {
        public GetLedgerReportQueryValidator()
        {
            RuleFor(x => x.Year).InclusiveBetween(2000, 2100);
            RuleFor(x => x.Month).InclusiveBetween(1, 12).When(x => x.Month != null);
        }
    }
}
