using AutoMapper;
using FinancialSuite.Application.LedgerTransaction.Calculations;
using FinancialSuite.Application.LedgerTransaction.Commands.Create;
using FinancialSuite.Application.LedgerTransaction.Commands.Update;

namespace FinancialSuite.Application.LedgerTransaction.Dtos
{
    public class LedgerTransactionProfile : Profile
    {
        public LedgerTransactionProfile()
        {
            CreateMap<Domain.Entities.LedgerTransaction, LedgerTransactionDto>()
                .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(src => LedgerCategories.DisplayName(src.Category == null ? null : src.Category.Value)))
                .ForMember(dest => dest.CategoryDetailName, opt => opt.MapFrom(src => src.CategoryDetail == null ? string.Empty : src.CategoryDetail.DisplayValue))
                .ForMember(dest => dest.PaymentMethodName, opt => opt.MapFrom(src => src.PaymentMethod == null ? string.Empty : src.PaymentMethod.DisplayValue))
                .ForMember(dest => dest.Source, opt => opt.MapFrom(src => LedgerCategories.Source(src)))
                .ForMember(dest => dest.LoanId, opt => opt.MapFrom(src => src.LoanPayment == null ? (Guid?)null : src.LoanPayment.LoanId))
                .ForMember(dest => dest.LoanName, opt => opt.MapFrom(src => src.LoanPayment == null || src.LoanPayment.Loan == null ? string.Empty : src.LoanPayment.Loan.Name))
                .ForMember(dest => dest.ScheduledPaymentName, opt => opt.MapFrom(src => src.ScheduledPayment == null ? string.Empty : src.ScheduledPayment.Name))
                .ForMember(dest => dest.DateCreated, opt => opt.MapFrom(src => src.DateCreated.ToString("MM-dd-yyyy")))
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => src.DateUpdated.ToString("MM-dd-yyyy")));

            CreateMap<CreateLedgerTransactionCommand, Domain.Entities.LedgerTransaction>()
                .ForMember(dest => dest.LoanPaymentId, opt => opt.Ignore())
                .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description.Trim()))
                .ForMember(dest => dest.ExternalReference, opt => opt.MapFrom(src => (src.ExternalReference ?? string.Empty).Trim()))
                .ForMember(dest => dest.Remarks, opt => opt.MapFrom(src => (src.Remarks ?? string.Empty).Trim()))
                .ForMember(dest => dest.ScheduledPeriodDate, opt => opt.Ignore())
                .ForMember(dest => dest.DateCreated, opt => opt.MapFrom(src => DateTime.Now))
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => DateTime.Now));

            CreateMap<UpdateLedgerTransactionCommand, Domain.Entities.LedgerTransaction>()
                .ForMember(dest => dest.LoanPaymentId, opt => opt.Ignore())
                .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description.Trim()))
                .ForMember(dest => dest.ExternalReference, opt => opt.MapFrom(src => (src.ExternalReference ?? string.Empty).Trim()))
                .ForMember(dest => dest.Remarks, opt => opt.MapFrom(src => (src.Remarks ?? string.Empty).Trim()))
                .ForMember(dest => dest.ScheduledPeriodDate, opt => opt.Ignore())
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => DateTime.Now));
        }
    }
}
