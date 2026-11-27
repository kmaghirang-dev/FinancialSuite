using MediatR;

namespace FinancialSuite.Application.DropDownDetails.Commands.Update
{
    public class UpdateDropDownDetailsCommand : IRequest
    {
        public Guid DropDownDetailId { get; set; }
        public Guid DropDownCategoryId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string DisplayValue { get; set; } = string.Empty;
        // Loan types only: advance is applied automatically to months that come due.
        public bool SupportsAutoDeduction { get; set; }
        // Payment methods only: offered when recording money in / money out.
        public bool ForMoneyIn { get; set; } = true;
        public bool ForMoneyOut { get; set; } = true;
        public string UpdatedBy { get; set; } = string.Empty;
    }
}
