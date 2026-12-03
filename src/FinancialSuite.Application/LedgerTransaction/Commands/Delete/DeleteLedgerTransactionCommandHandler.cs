using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.LedgerTransaction.Calculations;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LedgerTransaction.Commands.Delete
{
    public class DeleteLedgerTransactionCommandHandler(
        ILogger<DeleteLedgerTransactionCommandHandler> logger,
        ILedgerTransactionRepository repository) : IRequestHandler<DeleteLedgerTransactionCommand>
    {
        public async Task Handle(DeleteLedgerTransactionCommand request, CancellationToken cancellationToken)
        {
            var id = request.Id;
            var data = await repository.GetByIdAsync(id) ??
                       throw new NotFoundException(nameof(Domain.Entities.LedgerTransaction), id.ToString());
            if (data.LoanPaymentId != null) throw new ConflictException(LedgerCategories.LoanRowMessage);
            if (data.LedgerInstallmentId != null) throw new ConflictException(LedgerInstallment.Commands.LedgerInstallmentRules.RowMessage);

            await repository.DeleteAsync(data);
        }
    }
}
