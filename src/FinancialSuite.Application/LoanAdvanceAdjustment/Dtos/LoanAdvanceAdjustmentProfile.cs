using AutoMapper;
using FinancialSuite.Application.LoanAdvanceAdjustment.Commands.Create;
using FinancialSuite.Application.LoanAdvanceAdjustment.Commands.Update;

namespace FinancialSuite.Application.LoanAdvanceAdjustment.Dtos
{
    public class LoanAdvanceAdjustmentProfile : Profile
    {
        public LoanAdvanceAdjustmentProfile()
        {
            CreateMap<Domain.Entities.LoanAdvanceAdjustment, LoanAdvanceAdjustmentDto>()
                .ForMember(dest => dest.DateCreated, opt => opt.MapFrom(src => src.DateCreated.ToString("MM-dd-yyyy")))
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => src.DateUpdated.ToString("MM-dd-yyyy")));

            CreateMap<CreateLoanAdvanceAdjustmentCommand, Domain.Entities.LoanAdvanceAdjustment>()
                .ForMember(dest => dest.Notes, opt => opt.MapFrom(src => (src.Notes ?? string.Empty).Trim()))
                .ForMember(dest => dest.DateCreated, opt => opt.MapFrom(src => DateTime.Now))
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => DateTime.Now));

            CreateMap<UpdateLoanAdvanceAdjustmentCommand, Domain.Entities.LoanAdvanceAdjustment>()
                .ForMember(dest => dest.Notes, opt => opt.MapFrom(src => (src.Notes ?? string.Empty).Trim()))
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => DateTime.Now));
        }
    }
}
