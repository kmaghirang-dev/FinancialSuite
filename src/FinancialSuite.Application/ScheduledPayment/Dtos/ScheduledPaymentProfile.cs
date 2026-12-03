using AutoMapper;
using FinancialSuite.Application.LedgerTransaction.Calculations;
using FinancialSuite.Application.ScheduledPayment.Calculations;
using FinancialSuite.Application.ScheduledPayment.Commands.Create;
using FinancialSuite.Application.ScheduledPayment.Commands.Toggle;
using FinancialSuite.Application.ScheduledPayment.Commands.Update;

namespace FinancialSuite.Application.ScheduledPayment.Dtos
{
    public class ScheduledPaymentProfile : Profile
    {
        public const string Active = "Active";
        public const string Disabled = "Disabled";
        public const string Ended = "Ended";
        public const string Archived = "Archived";

        public ScheduledPaymentProfile()
        {
            CreateMap<Domain.Entities.ScheduledPayment, ScheduledPaymentDto>()
                .ForMember(dest => dest.CategoryId, opt => opt.Ignore())
                .ForMember(dest => dest.CategoryName, opt => opt.Ignore())
                .ForMember(dest => dest.CategoryDetailId, opt => opt.Ignore())
                .ForMember(dest => dest.CategoryDetailName, opt => opt.Ignore())
                .ForMember(dest => dest.CategoryPath, opt => opt.Ignore())
                .AfterMap((src, dest) => LedgerCategoryTree.Describe(dest, src.TransactionCategory))
                .ForMember(dest => dest.PaymentMethodName, opt => opt.MapFrom(src => src.PaymentMethod == null ? string.Empty : src.PaymentMethod.DisplayValue))
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => Status(src)))
                .ForMember(dest => dest.MonthlyEquivalent, opt => opt.MapFrom(src => ScheduledPaymentSchedule.MonthlyEquivalent(src)))
                .ForMember(dest => dest.TotalToDate, opt => opt.MapFrom(src => ScheduledPaymentSchedule.TotalToDate(src)))
                .ForMember(dest => dest.TransactionCount, opt => opt.MapFrom(src => src.Transactions.Count))
                .ForMember(dest => dest.DateCreated, opt => opt.MapFrom(src => src.DateCreated.ToString("MM-dd-yyyy")))
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => src.DateUpdated.ToString("MM-dd-yyyy")));

            // StartDate and NextGenerationDate are set from NextTransactionDate by ScheduledPaymentSchedule.
            CreateMap<CreateScheduledPaymentCommand, Domain.Entities.ScheduledPayment>()
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name.Trim()))
                .ForMember(dest => dest.Remarks, opt => opt.MapFrom(src => (src.Remarks ?? string.Empty).Trim()))
                .ForMember(dest => dest.DateCreated, opt => opt.MapFrom(src => DateTime.Now))
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => DateTime.Now))
                .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => true));

            // IsEnabled is changed only through the ON/OFF command.
            CreateMap<UpdateScheduledPaymentCommand, Domain.Entities.ScheduledPayment>()
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name.Trim()))
                .ForMember(dest => dest.Remarks, opt => opt.MapFrom(src => (src.Remarks ?? string.Empty).Trim()))
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => DateTime.Now));

            CreateMap<ToggleScheduledPaymentCommand, Domain.Entities.ScheduledPayment>()
                .ForMember(dest => dest.DateUpdated, opt => opt.MapFrom(src => DateTime.Now));
        }

        public static string Status(Domain.Entities.ScheduledPayment schedule)
        {
            if (!schedule.IsActive) return Archived;
            if (schedule.NextGenerationDate == null) return Ended;
            return schedule.IsEnabled ? Active : Disabled;
        }
    }
}
