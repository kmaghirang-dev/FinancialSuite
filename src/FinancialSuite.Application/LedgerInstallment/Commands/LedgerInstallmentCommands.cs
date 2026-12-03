using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using FinancialSuite.Application.CreditCard.Commands;
using FinancialSuite.Application.LedgerInstallment.Calculations;
using FinancialSuite.Application.Users;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.LedgerInstallment.Commands
{
    // ---- Create: the installment and all its months at once ----

    public class CreateLedgerInstallmentCommand : IRequest<Guid>, ILedgerInstallmentFields
    {
        public string TransactionType { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public Guid TransactionCategoryId { get; set; }
        public Guid PaymentMethodId { get; set; }
        public DateOnly FirstDueDate { get; set; }
        public int TermMonths { get; set; }
        // Exactly one: the total (split over the months, the last taking the rounding) or the monthly amount.
        public decimal? TotalAmount { get; set; }
        public decimal? MonthlyAmount { get; set; }
        public string? Remarks { get; set; }
    }

    public class CreateLedgerInstallmentCommandValidator : AbstractValidator<CreateLedgerInstallmentCommand>
    {
        public CreateLedgerInstallmentCommandValidator()
        {
            Include(new LedgerInstallmentFieldsValidator());

            RuleFor(x => x)
                .Must(x => (x.TotalAmount == null) != (x.MonthlyAmount == null))
                .WithName("Amount")
                .WithMessage("Enter either the total amount or the monthly amount.");

            RuleFor(x => x.TotalAmount!.Value).ValidAmount()
                .WithName("Total Amount")
                .When(x => x.TotalAmount != null);
            // Every month gets at least one centavo.
            RuleFor(x => x.TotalAmount!.Value)
                .Must((x, total) => total >= 0.01m * x.TermMonths)
                .WithName("Total Amount")
                .WithMessage("The total is too small to split over that many months.")
                .When(x => x.TotalAmount != null && x.TermMonths > 0);

            RuleFor(x => x.MonthlyAmount!.Value).ValidAmount()
                .WithName("Monthly Amount")
                .When(x => x.MonthlyAmount != null);
            RuleFor(x => x.MonthlyAmount!.Value)
                .Must((x, monthly) => monthly * x.TermMonths <= CreditCardRules.MaxAmount)
                .WithName("Monthly Amount")
                .WithMessage("The total of the months is too large.")
                .When(x => x.MonthlyAmount != null);
        }
    }

    public class CreateLedgerInstallmentCommandHandler(
        ILogger<CreateLedgerInstallmentCommandHandler> logger,
        IUserContext userContext,
        ILedgerInstallmentRepository repository,
        ILedgerTransactionRepository ledgerRepository) : IRequestHandler<CreateLedgerInstallmentCommand, Guid>
    {
        public async Task<Guid> Handle(CreateLedgerInstallmentCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;
            var (category, paymentMethod) = await LedgerInstallmentLookups.CheckAsync(request, ledgerRepository);

            var amounts = request.TotalAmount is { } total
                ? InstallmentSchedule.Split(total, request.TermMonths)
                : Enumerable.Repeat(request.MonthlyAmount!.Value, request.TermMonths).ToList();

            var now = DateTime.Now;
            var installment = new Domain.Entities.LedgerInstallment
            {
                LedgerInstallmentId = Guid.NewGuid(),
                MonthlyAmount = amounts[0],
                CreatedBy = currentUser.UserName,
                DateCreated = now,
                UpdatedBy = currentUser.UserName,
                DateUpdated = now
            };
            LedgerInstallmentLookups.ApplyFields(installment, request, category, paymentMethod);

            InstallmentSchedule.Apply(installment, DateOnly.FromDateTime(DateTime.Today), currentUser.UserName, now);
            foreach (var month in installment.Transactions) month.Amount = amounts[month.InstallmentNumber!.Value - 1];

            repository.Add(installment);
            await repository.SaveChanges();
            return installment.LedgerInstallmentId;
        }
    }

    // ---- Update: name, category, payment method, dates and number of months; applies to every month ----

    public class UpdateLedgerInstallmentCommand : IRequest, ILedgerInstallmentFields
    {
        public Guid LedgerInstallmentId { get; set; }
        public string TransactionType { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public Guid TransactionCategoryId { get; set; }
        public Guid PaymentMethodId { get; set; }
        public DateOnly FirstDueDate { get; set; }
        public int TermMonths { get; set; }
        public string? Remarks { get; set; }
    }

    public class UpdateLedgerInstallmentCommandValidator : AbstractValidator<UpdateLedgerInstallmentCommand>
    {
        public UpdateLedgerInstallmentCommandValidator()
        {
            Include(new LedgerInstallmentFieldsValidator());
        }
    }

    // A longer term adds months at the usual monthly amount; a shorter one removes the last months, but never one that
    // is already past (the whole change is refused then).
    public class UpdateLedgerInstallmentCommandHandler(
        ILogger<UpdateLedgerInstallmentCommandHandler> logger,
        IUserContext userContext,
        ILedgerInstallmentRepository repository,
        ILedgerTransactionRepository ledgerRepository) : IRequestHandler<UpdateLedgerInstallmentCommand>
    {
        public async Task Handle(UpdateLedgerInstallmentCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;
            var id = request.LedgerInstallmentId;
            var installment = await repository.GetByIdAsync(id) ??
                              throw new NotFoundException(nameof(Domain.Entities.LedgerInstallment), id.ToString());

            var (category, paymentMethod) = await LedgerInstallmentLookups.CheckAsync(request, ledgerRepository);

            var now = DateTime.Now;
            LedgerInstallmentLookups.ApplyFields(installment, request, category, paymentMethod);
            installment.UpdatedBy = currentUser.UserName;
            installment.DateUpdated = now;

            var removed = InstallmentSchedule.Apply(installment, DateOnly.FromDateTime(DateTime.Today), currentUser.UserName, now);
            foreach (var month in removed) repository.RemoveMonth(month);

            await repository.SaveChanges();
        }
    }

    // ---- One month: its amount (for this month, this and later months, or all) and its own remarks ----

    public class UpdateLedgerInstallmentMonthCommand : IRequest
    {
        public Guid LedgerInstallmentId { get; set; }
        // From the route (set after model validation); an unknown month is a 404 from the handler.
        public int InstallmentNumber { get; set; }
        public decimal Amount { get; set; }
        // InstallmentAmountScopes.
        public string Scope { get; set; } = InstallmentAmountScopes.ThisAndLater;
        // This month only.
        public string? Remarks { get; set; }
    }

    public class UpdateLedgerInstallmentMonthCommandValidator : AbstractValidator<UpdateLedgerInstallmentMonthCommand>
    {
        public UpdateLedgerInstallmentMonthCommandValidator()
        {
            RuleFor(x => x.Amount).ValidAmount();
            RuleFor(x => x.Scope)
                .Must(value => InstallmentAmountScopes.All.Contains(value))
                .WithMessage("'Scope' must be ThisMonth, ThisAndLater or AllMonths.");
            RuleFor(x => x.Remarks).MaximumLength(1000);
        }
    }

    public class UpdateLedgerInstallmentMonthCommandHandler(
        ILogger<UpdateLedgerInstallmentMonthCommandHandler> logger,
        IUserContext userContext,
        ILedgerInstallmentRepository repository) : IRequestHandler<UpdateLedgerInstallmentMonthCommand>
    {
        public async Task Handle(UpdateLedgerInstallmentMonthCommand request, CancellationToken cancellationToken)
        {
            var currentUser = userContext.GetCurrentUser()!;
            var id = request.LedgerInstallmentId;
            var installment = await repository.GetByIdAsync(id) ??
                              throw new NotFoundException(nameof(Domain.Entities.LedgerInstallment), id.ToString());
            var month = installment.Transactions.FirstOrDefault(x => x.InstallmentNumber == request.InstallmentNumber) ??
                        throw new NotFoundException("Installment month", request.InstallmentNumber.ToString());

            var now = DateTime.Now;
            InstallmentSchedule.ChangeAmount(installment, request.InstallmentNumber, request.Amount, request.Scope, currentUser.UserName, now);
            month.Remarks = (request.Remarks ?? string.Empty).Trim();
            installment.UpdatedBy = currentUser.UserName;
            installment.DateUpdated = now;

            await repository.SaveChanges();
        }
    }

    // ---- Delete: the installment and every month, past ones included (the UI confirms first) ----

    public class DeleteLedgerInstallmentCommand(Guid id) : IRequest
    {
        public Guid Id { get; } = id;
    }

    public class DeleteLedgerInstallmentCommandHandler(
        ILogger<DeleteLedgerInstallmentCommandHandler> logger,
        ILedgerInstallmentRepository repository) : IRequestHandler<DeleteLedgerInstallmentCommand>
    {
        public async Task Handle(DeleteLedgerInstallmentCommand request, CancellationToken cancellationToken)
        {
            var installment = await repository.GetByIdAsync(request.Id) ??
                              throw new NotFoundException(nameof(Domain.Entities.LedgerInstallment), request.Id.ToString());

            foreach (var month in installment.Transactions.ToList()) repository.RemoveMonth(month);
            await repository.DeleteAsync(installment);
        }
    }
}
