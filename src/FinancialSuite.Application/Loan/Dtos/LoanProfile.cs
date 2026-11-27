using AutoMapper;
using FinancialSuite.Application.Loan.Commands.Create;
using FinancialSuite.Application.Loan.Commands.Toggle;
using FinancialSuite.Application.Loan.Commands.Update;

namespace FinancialSuite.Application.Loan.Dtos
{
    public class LoanProfile : Profile
    {
        public LoanProfile()
        {
            CreateMap<Domain.Entities.Loan, LoanDto>()
                .ForMember(dest => dest.DateCreated, opt => opt.MapFrom(src => src.DateCreated.ToString("MM-dd-yyyy")))
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => src.DateUpdated.ToString("MM-dd-yyyy")));

            CreateMap<Domain.Entities.Loan, LoanDetailDto>()
                .IncludeBase<Domain.Entities.Loan, LoanDto>()
                .ForMember(dest => dest.Periods, opt => opt.Ignore())
                .ForMember(dest => dest.Payments, opt => opt.Ignore())
                .ForMember(dest => dest.AdvanceDeductions, opt => opt.Ignore())
                .ForMember(dest => dest.AdvanceAdjustments, opt => opt.Ignore());

            // The amounts and term are resolved by LoanTerms and set by the handlers.
            CreateMap<CreateLoanCommand, Domain.Entities.Loan>()
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name.Trim()))
                .ForMember(dest => dest.PaymentMethod, opt => opt.MapFrom(src => (src.PaymentMethod ?? string.Empty).Trim()))
                .ForMember(dest => dest.Notes, opt => opt.MapFrom(src => (src.Notes ?? string.Empty).Trim()))
                .ForMember(dest => dest.TotalAmount, opt => opt.Ignore())
                .ForMember(dest => dest.MonthlyAmortization, opt => opt.Ignore())
                .ForMember(dest => dest.TermUnit, opt => opt.Ignore())
                .ForMember(dest => dest.DateCreated, opt => opt.MapFrom(src => DateTime.Now))
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => DateTime.Now))
                .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => true));

            CreateMap<UpdateLoanCommand, Domain.Entities.Loan>()
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name.Trim()))
                .ForMember(dest => dest.PaymentMethod, opt => opt.MapFrom(src => (src.PaymentMethod ?? string.Empty).Trim()))
                .ForMember(dest => dest.Notes, opt => opt.MapFrom(src => (src.Notes ?? string.Empty).Trim()))
                .ForMember(dest => dest.TotalAmount, opt => opt.Ignore())
                .ForMember(dest => dest.MonthlyAmortization, opt => opt.Ignore())
                .ForMember(dest => dest.TermUnit, opt => opt.Ignore())
                .ForMember(dest => dest.Status, opt => opt.Ignore())
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => DateTime.Now));

            CreateMap<ToggleLoanCommand, Domain.Entities.Loan>()
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => DateTime.Now));
        }
    }
}
