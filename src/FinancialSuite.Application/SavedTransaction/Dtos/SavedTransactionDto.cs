using AutoMapper;
using FinancialSuite.Application.LedgerTransaction.Calculations;
using FinancialSuite.Application.SavedTransaction.Commands.Create;
using FinancialSuite.Application.SavedTransaction.Commands.Update;

namespace FinancialSuite.Application.SavedTransaction.Dtos
{
    public class SavedTransactionDto : ILedgerCategoryFields
    {
        public Guid SavedTransactionId { get; set; }
        public string TransactionType { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal? Amount { get; set; }
        public Guid TransactionCategoryId { get; set; }
        public Guid CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public Guid? CategoryDetailId { get; set; }
        public string CategoryDetailName { get; set; } = string.Empty;
        public string CategoryPath { get; set; } = string.Empty;
        // False when the category was deactivated after saving (the form leaves it empty then).
        public bool CategoryIsActive { get; set; }
        public Guid? PaymentMethodId { get; set; }
        public string PaymentMethodName { get; set; } = string.Empty;
        public int? DueDay { get; set; }
        public string Remarks { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public string DateCreated { get; set; } = string.Empty;
        public string UpdatedBy { get; set; } = string.Empty;
        public string DateUpdated { get; set; } = string.Empty;
    }

    public class SavedTransactionProfile : Profile
    {
        public SavedTransactionProfile()
        {
            CreateMap<Domain.Entities.SavedTransaction, SavedTransactionDto>()
                .ForMember(dest => dest.CategoryId, opt => opt.Ignore())
                .ForMember(dest => dest.CategoryName, opt => opt.Ignore())
                .ForMember(dest => dest.CategoryDetailId, opt => opt.Ignore())
                .ForMember(dest => dest.CategoryDetailName, opt => opt.Ignore())
                .ForMember(dest => dest.CategoryPath, opt => opt.Ignore())
                .ForMember(dest => dest.CategoryIsActive, opt => opt.MapFrom(src => src.TransactionCategory != null && LedgerCategoryTree.Chain(src.TransactionCategory).All(x => x.IsActive)))
                .ForMember(dest => dest.PaymentMethodName, opt => opt.MapFrom(src => src.PaymentMethod == null ? string.Empty : src.PaymentMethod.DisplayValue))
                .ForMember(dest => dest.DateCreated, opt => opt.MapFrom(src => src.DateCreated.ToString("MM-dd-yyyy")))
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => src.DateUpdated.ToString("MM-dd-yyyy")))
                .AfterMap((src, dest) => LedgerCategoryTree.Describe(dest, src.TransactionCategory));

            CreateMap<CreateSavedTransactionCommand, Domain.Entities.SavedTransaction>()
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name.Trim()))
                .ForMember(dest => dest.Description, opt => opt.MapFrom(src => (src.Description ?? string.Empty).Trim()))
                .ForMember(dest => dest.Remarks, opt => opt.MapFrom(src => (src.Remarks ?? string.Empty).Trim()))
                .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => true))
                .ForMember(dest => dest.DateCreated, opt => opt.MapFrom(src => DateTime.Now))
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => DateTime.Now));

            CreateMap<UpdateSavedTransactionCommand, Domain.Entities.SavedTransaction>()
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name.Trim()))
                .ForMember(dest => dest.Description, opt => opt.MapFrom(src => (src.Description ?? string.Empty).Trim()))
                .ForMember(dest => dest.Remarks, opt => opt.MapFrom(src => (src.Remarks ?? string.Empty).Trim()))
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => DateTime.Now));
        }
    }
}
