using FluentValidation;

namespace FinancialSuite.Application.LedgerTransaction.Commands.Update
{
    public class UpdateLedgerTransactionCommandValidator : AbstractValidator<UpdateLedgerTransactionCommand>
    {
        public UpdateLedgerTransactionCommandValidator()
        {
            Include(new LedgerTransactionFieldsValidator());
        }
    }
}
