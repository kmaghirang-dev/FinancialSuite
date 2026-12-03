using AutoMapper;
using FinancialSuite.Application.LedgerTransaction.Calculations;

namespace FinancialSuite.Application.LedgerInstallment.Dtos
{
    public class LedgerInstallmentMonthDto
    {
        public Guid LedgerTransactionId { get; set; }
        public int InstallmentNumber { get; set; }
        public DateOnly TransactionDate { get; set; }
        public decimal Amount { get; set; }
        public string Remarks { get; set; } = string.Empty;
        // Due on or before today.
        public bool IsPast { get; set; }
    }

    public class LedgerInstallmentDto : ILedgerCategoryFields
    {
        // The reference every month shares.
        public Guid LedgerInstallmentId { get; set; }
        public string TransactionType { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public Guid TransactionCategoryId { get; set; }
        public Guid CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public Guid? CategoryDetailId { get; set; }
        public string CategoryDetailName { get; set; } = string.Empty;
        public string CategoryPath { get; set; } = string.Empty;
        // False when the category was deactivated later (the form asks for a new one then).
        public bool CategoryIsActive { get; set; }
        public Guid PaymentMethodId { get; set; }
        public string PaymentMethodName { get; set; } = string.Empty;
        public DateOnly FirstDueDate { get; set; }
        public DateOnly? LastDueDate { get; set; }
        public int TermMonths { get; set; }
        public decimal MonthlyAmount { get; set; }
        // Sum of the months.
        public decimal TotalAmount { get; set; }
        // Months due on or before today, and what is still to come.
        public int PastCount { get; set; }
        public decimal PastAmount { get; set; }
        public decimal RemainingAmount { get; set; }
        public DateOnly? NextDueDate { get; set; }
        // Active while months are still to come; Completed after the last one.
        public string Status { get; set; } = string.Empty;
        public string Remarks { get; set; } = string.Empty;
        public List<LedgerInstallmentMonthDto> Months { get; set; } = new();
        public string CreatedBy { get; set; } = string.Empty;
        public string DateCreated { get; set; } = string.Empty;
        public string UpdatedBy { get; set; } = string.Empty;
        public string DateUpdated { get; set; } = string.Empty;
    }

    public class LedgerInstallmentProfile : Profile
    {
        public LedgerInstallmentProfile()
        {
            CreateMap<Domain.Entities.LedgerInstallment, LedgerInstallmentDto>()
                .ForMember(dest => dest.CategoryId, opt => opt.Ignore())
                .ForMember(dest => dest.CategoryName, opt => opt.Ignore())
                .ForMember(dest => dest.CategoryDetailId, opt => opt.Ignore())
                .ForMember(dest => dest.CategoryDetailName, opt => opt.Ignore())
                .ForMember(dest => dest.CategoryPath, opt => opt.Ignore())
                .ForMember(dest => dest.CategoryIsActive, opt => opt.MapFrom(src => src.TransactionCategory != null && LedgerCategoryTree.Chain(src.TransactionCategory).All(x => x.IsActive)))
                .ForMember(dest => dest.PaymentMethodName, opt => opt.MapFrom(src => src.PaymentMethod == null ? string.Empty : src.PaymentMethod.DisplayValue))
                .ForMember(dest => dest.LastDueDate, opt => opt.Ignore())
                .ForMember(dest => dest.TotalAmount, opt => opt.Ignore())
                .ForMember(dest => dest.PastCount, opt => opt.Ignore())
                .ForMember(dest => dest.PastAmount, opt => opt.Ignore())
                .ForMember(dest => dest.RemainingAmount, opt => opt.Ignore())
                .ForMember(dest => dest.NextDueDate, opt => opt.Ignore())
                .ForMember(dest => dest.Status, opt => opt.Ignore())
                .ForMember(dest => dest.Months, opt => opt.Ignore())
                .ForMember(dest => dest.DateCreated, opt => opt.MapFrom(src => src.DateCreated.ToString("MM-dd-yyyy")))
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => src.DateUpdated.ToString("MM-dd-yyyy")))
                .AfterMap((src, dest) =>
                {
                    LedgerCategoryTree.Describe(dest, src.TransactionCategory);
                    Summarize(dest, src.Transactions, DateOnly.FromDateTime(DateTime.Today));
                });
        }

        public static void Summarize(LedgerInstallmentDto dest, IEnumerable<Domain.Entities.LedgerTransaction> transactions, DateOnly today)
        {
            dest.Months = transactions
                .OrderBy(x => x.InstallmentNumber)
                .Select(x => new LedgerInstallmentMonthDto
                {
                    LedgerTransactionId = x.LedgerTransactionId,
                    InstallmentNumber = x.InstallmentNumber ?? 0,
                    TransactionDate = x.TransactionDate,
                    Amount = x.Amount,
                    Remarks = x.Remarks,
                    IsPast = x.TransactionDate <= today
                })
                .ToList();

            var past = dest.Months.Where(x => x.IsPast).ToList();
            var upcoming = dest.Months.Where(x => !x.IsPast).ToList();
            dest.TotalAmount = dest.Months.Sum(x => x.Amount);
            dest.PastCount = past.Count;
            dest.PastAmount = past.Sum(x => x.Amount);
            dest.RemainingAmount = upcoming.Sum(x => x.Amount);
            dest.NextDueDate = upcoming.FirstOrDefault()?.TransactionDate;
            dest.LastDueDate = dest.Months.LastOrDefault()?.TransactionDate;
            dest.Status = upcoming.Count > 0 ? "Active" : "Completed";
        }
    }
}
