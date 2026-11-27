using FluentValidation;

namespace FinancialSuite.Application.ScheduledPayment.Queries.GetOverview
{
    public class GetScheduledPaymentOverviewQueryValidator : AbstractValidator<GetScheduledPaymentOverviewQuery>
    {
        public GetScheduledPaymentOverviewQueryValidator()
        {
            RuleFor(x => x.Days).InclusiveBetween(1, 366);
        }
    }
}
