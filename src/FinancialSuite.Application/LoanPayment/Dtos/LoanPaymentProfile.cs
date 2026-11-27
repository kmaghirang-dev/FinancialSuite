using AutoMapper;
using FinancialSuite.Application.LoanAdvanceDeduction.Dtos;
using FinancialSuite.Application.LoanPayment.Commands.Create;
using FinancialSuite.Application.LoanPayment.Commands.Update;

namespace FinancialSuite.Application.LoanPayment.Dtos
{
    public class LoanPaymentProfile : Profile
    {
        public LoanPaymentProfile()
        {
            CreateMap<Domain.Entities.LoanPayment, LoanPaymentDto>()
                .ForMember(dest => dest.DateCreated, opt => opt.MapFrom(src => src.DateCreated.ToString("MM-dd-yyyy")))
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => src.DateUpdated.ToString("MM-dd-yyyy")));

            CreateMap<Domain.Entities.LoanAdvanceDeduction, LoanAdvanceDeductionDto>()
                .ForMember(dest => dest.DateCreated, opt => opt.MapFrom(src => src.DateCreated.ToString("MM-dd-yyyy")));

            // AppliedAmount and AdvanceAmount are set by LoanAllocator; PeriodNumber may be defaulted by the handler.
            CreateMap<CreateLoanPaymentCommand, Domain.Entities.LoanPayment>()
                .ForMember(dest => dest.PeriodNumber, opt => opt.Ignore())
                .ForMember(dest => dest.ReferenceNumber, opt => opt.MapFrom(src => (src.ReferenceNumber ?? string.Empty).Trim()))
                .ForMember(dest => dest.Notes, opt => opt.MapFrom(src => (src.Notes ?? string.Empty).Trim()))
                .ForMember(dest => dest.DateCreated, opt => opt.MapFrom(src => DateTime.Now))
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => DateTime.Now));

            CreateMap<UpdateLoanPaymentCommand, Domain.Entities.LoanPayment>()
                .ForMember(dest => dest.PeriodNumber, opt => opt.MapFrom(src => src.PeriodNumber!.Value))
                .ForMember(dest => dest.ReferenceNumber, opt => opt.MapFrom(src => (src.ReferenceNumber ?? string.Empty).Trim()))
                .ForMember(dest => dest.Notes, opt => opt.MapFrom(src => (src.Notes ?? string.Empty).Trim()))
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => DateTime.Now));
        }
    }
}
