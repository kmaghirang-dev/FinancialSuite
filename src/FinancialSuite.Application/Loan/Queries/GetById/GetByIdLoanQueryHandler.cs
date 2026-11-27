using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.Loan.Calculations;
using FinancialSuite.Application.Loan.Dtos;
using FinancialSuite.Application.LoanAdvanceAdjustment.Dtos;
using FinancialSuite.Application.LoanAdvanceDeduction.Dtos;
using FinancialSuite.Application.LoanPayment.Dtos;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.Loan.Queries.GetById
{
    public class GetByIdLoanQueryHandler(ILogger<GetByIdLoanQueryHandler> logger, IMapper mapper, ILoanRepository repository) : IRequestHandler<GetByIdLoanQuery, LoanDetailDto>
    {
        public async Task<LoanDetailDto> Handle(GetByIdLoanQuery request, CancellationToken cancellationToken)
        {
            var id = request.Id;
            var data = await repository.GetWithHistoryAsync(id) ??
                       throw new NotFoundException(nameof(Domain.Entities.Loan), id.ToString());

            var ledger = LoanLedgerCalculator.Calculate(data, DateOnly.FromDateTime(DateTime.Today));
            var dto = mapper.Map<LoanDetailDto>(data);
            dto.WithLedger(data, ledger);
            dto.Periods = ledger.Periods;

            dto.Payments = data.Payments
                .OrderByDescending(x => x.PaymentDate)
                .ThenByDescending(x => x.DateCreated)
                .Select(mapper.Map<LoanPaymentDto>)
                .ToList();

            dto.AdvanceDeductions = data.AdvanceDeductions
                .OrderByDescending(x => x.PeriodNumber)
                .ThenByDescending(x => x.DateCreated)
                .Select(mapper.Map<LoanAdvanceDeductionDto>)
                .ToList();

            dto.AdvanceAdjustments = data.AdvanceAdjustments
                .OrderByDescending(x => x.AdjustmentDate)
                .ThenByDescending(x => x.DateCreated)
                .Select(mapper.Map<LoanAdvanceAdjustmentDto>)
                .ToList();

            return dto;
        }
    }
}
