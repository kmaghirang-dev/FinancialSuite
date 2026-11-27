using MediatR;

namespace FinancialSuite.Application.LedgerTransaction.Commands.Delete
{
    // Deleting a generated row does not bring it back: the schedule has already moved past that billing date.
    public class DeleteLedgerTransactionCommand(Guid id) : IRequest
    {
        public Guid Id { get; } = id;
    }
}
