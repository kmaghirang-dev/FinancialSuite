using AutoMapper;
using FinancialSuite.Application.CreditCard.Calculations;
using FinancialSuite.Application.CreditCardInstallmentPlan.Commands.Create;
using FinancialSuite.Application.CreditCardInstallmentPlan.Commands.Update;

namespace FinancialSuite.Application.CreditCardInstallmentPlan.Dtos
{
    public class CreditCardInstallmentPlanProfile : Profile
    {
        public CreditCardInstallmentPlanProfile()
        {
            CreateMap<Domain.Entities.CreditCardInstallmentPlan, CreditCardInstallmentPlanDto>()
                .ForMember(dest => dest.CreditCardName, opt => opt.MapFrom(src => src.CreditCard == null ? string.Empty : CreditCardOverviewCalculator.DisplayName(src.CreditCard)))
                .ForMember(dest => dest.Schedule, opt => opt.Ignore())
                .ForMember(dest => dest.DateCreated, opt => opt.MapFrom(src => src.DateCreated.ToString("MM-dd-yyyy")))
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => src.DateUpdated.ToString("MM-dd-yyyy")));

            CreateMap<CreateCreditCardInstallmentPlanCommand, Domain.Entities.CreditCardInstallmentPlan>()
                .ForMember(dest => dest.Reference, opt => opt.MapFrom(src => (src.Reference ?? string.Empty).Trim()))
                .ForMember(dest => dest.Notes, opt => opt.MapFrom(src => (src.Notes ?? string.Empty).Trim()))
                .ForMember(dest => dest.DateCreated, opt => opt.MapFrom(src => DateTime.Now))
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => DateTime.Now));

            CreateMap<UpdateCreditCardInstallmentPlanCommand, Domain.Entities.CreditCardInstallmentPlan>()
                .ForMember(dest => dest.Reference, opt => opt.MapFrom(src => (src.Reference ?? string.Empty).Trim()))
                .ForMember(dest => dest.Notes, opt => opt.MapFrom(src => (src.Notes ?? string.Empty).Trim()))
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => DateTime.Now));
        }
    }
}
