using FluentValidation;

namespace FinancialSuite.Application.LedgerTransaction.Commands.Create
{
    public class CreateLedgerTransactionCommandValidator : AbstractValidator<CreateLedgerTransactionCommand>
    {
        public CreateLedgerTransactionCommandValidator()
        {
            Include(new LedgerTransactionFieldsValidator());
        }
    }
}
