using System.ComponentModel.DataAnnotations;

namespace FinancialSuite.Domain.Entities
{
    // A loan paid in equal monthly amortizations (principal only, no interest). The last month absorbs rounding:
    // final amortization = TotalAmount - MonthlyAmortization * (TermMonths - 1). Everything else is derived by LoanCalculator.
    public class Loan
    {
        [Key]
        public Guid LoanId { get; set; }
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;
        // DropDownDetail in the LoanType category. Its SupportsAutoDeduction flag decides whether advances are applied automatically.
        public Guid LoanTypeId { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal MonthlyAmortization { get; set; }
        // The term is always stored in months; TermUnit ("Years" or "Months") is only how it is displayed.
        public int TermMonths { get; set; }
        [MaxLength(10)]
        public string TermUnit { get; set; } = string.Empty;
        public DateOnly StartDate { get; set; }
        public int PaymentDueDay { get; set; }
        [MaxLength(100)]
        public string PaymentMethod { get; set; } = string.Empty;
        [MaxLength(1000)]
        public string Notes { get; set; } = string.Empty;
        // Active / FullyPaid (set automatically from the balance) / Inactive (set by the user, kept until changed).
        [MaxLength(20)]
        public string Status { get; set; } = string.Empty;
        [MaxLength(100)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime DateCreated { get; set; }
        [MaxLength(100)]
        public string UpdatedBy { get; set; } = string.Empty;
        public DateTime DateUpdated { get; set; }
        // False = archived: kept with its history but left out of the dashboard.
        public bool IsActive { get; set; }
        public DropDownDetail? LoanType { get; set; }
        public List<LoanPayment> Payments { get; set; } = new List<LoanPayment>();
        public List<LoanAdvanceDeduction> AdvanceDeductions { get; set; } = new List<LoanAdvanceDeduction>();
        public List<LoanAdvanceAdjustment> AdvanceAdjustments { get; set; } = new List<LoanAdvanceAdjustment>();
    }
}
