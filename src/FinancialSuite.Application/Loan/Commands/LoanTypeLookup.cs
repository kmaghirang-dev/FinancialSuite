using FinancialSuite.Application.Loan.Calculations;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.Loan.Commands
{
    internal static class LoanTypeLookup
    {
        // The type must be an active detail of the LoanType dropdown category.
        public static async Task<DropDownDetail> GetAsync(ILoanRepository repository, Guid loanTypeId)
        {
            var type = await repository.GetLoanTypeAsync(loanTypeId);
            if (type == null || type.DropDownCategory?.Value != DropDownCategoryValues.LoanType)
                throw new NotFoundException("LoanType", loanTypeId.ToString());
            return type;
        }

        // Validation has already checked the terms; this only fails if the command bypassed it.
        public static ResolvedLoanTerms ResolveTerms(ILoanFields fields)
        {
            var (terms, error) = LoanTerms.Resolve(fields.TotalAmount, fields.MonthlyAmortization, fields.TermValue, fields.TermUnit);
            return terms ?? throw new ConflictException(error!);
        }
    }
}
