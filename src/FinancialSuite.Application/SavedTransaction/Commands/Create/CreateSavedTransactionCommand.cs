using FluentValidation;
using MediatR;

namespace FinancialSuite.Application.SavedTransaction.Commands.Create
{
    public class CreateSavedTransactionCommand : IRequest<Guid>, ISavedTransactionFields
    {
        public string TransactionType { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal? Amount { get; set; }
        public Guid TransactionCategoryId { get; set; }
        public Guid? PaymentMethodId { get; set; }
        public int? DueDay { get; set; }
        public string? Remarks { get; set; }
    }

    public class CreateSavedTransactionCommandValidator : AbstractValidator<CreateSavedTransactionCommand>
    {
        public CreateSavedTransactionCommandValidator()
        {
            Include(new SavedTransactionFieldsValidator());
        }
    }
}
