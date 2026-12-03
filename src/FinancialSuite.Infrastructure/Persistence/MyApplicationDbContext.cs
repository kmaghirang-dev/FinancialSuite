using Microsoft.EntityFrameworkCore;
using FinancialSuite.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Interfaces;

namespace FinancialSuite.Infrastructure.Persistence
{
    public class MyApplicationDbContext(DbContextOptions<MyApplicationDbContext> options, IDataOwnershipContext ownershipContext) : IdentityDbContext<User>(options)
    {
        private const string OwnershipProperty = "CreatedBy";

        // Read by the ownership query filters on every query.
        private bool IsSystemOperation => ownershipContext.IsSystemOperation;
        private string? CurrentUserEmail => ownershipContext.CurrentUserEmail;

        internal DbSet<DropDownDetail> DropDownDetails { get; set; }
        internal DbSet<DropDownCategory> DropDownCategories { get; set; }
        internal DbSet<ErrorLog> ErrorLogs { get; set; }
        internal DbSet<CreditCard> CreditCards { get; set; }
        internal DbSet<CreditCardStatement> CreditCardStatements { get; set; }
        internal DbSet<CreditCardPayment> CreditCardPayments { get; set; }
        internal DbSet<CreditCardInstallmentPlan> CreditCardInstallmentPlans { get; set; }
        internal DbSet<Loan> Loans { get; set; }
        internal DbSet<LoanPayment> LoanPayments { get; set; }
        internal DbSet<LoanAdvanceDeduction> LoanAdvanceDeductions { get; set; }
        internal DbSet<LoanAdvanceAdjustment> LoanAdvanceAdjustments { get; set; }
        internal DbSet<LedgerTransaction> LedgerTransactions { get; set; }
        internal DbSet<ScheduledPayment> ScheduledPayments { get; set; }
        internal DbSet<SavedTransaction> SavedTransactions { get; set; }
        internal DbSet<LedgerInstallment> LedgerInstallments { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<DropDownDetail>()
                .HasOne(x => x.DropDownCategory)
                .WithMany(x => x.DropDownDetails)
                .HasForeignKey(x => x.DropDownCategoryId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<CreditCardStatement>()
                .HasOne(x => x.CreditCard)
                .WithMany(x => x.Statements)
                .HasForeignKey(x => x.CreditCardId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<CreditCardPayment>()
                .HasOne(x => x.CreditCard)
                .WithMany(x => x.Payments)
                .HasForeignKey(x => x.CreditCardId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<CreditCard>().Property(x => x.CreditLimit).HasPrecision(18, 2);
            modelBuilder.Entity<CreditCard>().Property(x => x.InitialBalance).HasPrecision(18, 2);
            modelBuilder.Entity<CreditCardStatement>().Property(x => x.OpeningBalance).HasPrecision(18, 2);
            modelBuilder.Entity<CreditCardStatement>().Property(x => x.ClosingBalance).HasPrecision(18, 2);
            modelBuilder.Entity<CreditCardPayment>().Property(x => x.Amount).HasPrecision(18, 2);
            modelBuilder.Entity<CreditCardStatement>().Property(x => x.Purchases).HasPrecision(18, 2);
            modelBuilder.Entity<CreditCardStatement>().Property(x => x.InterestCharges).HasPrecision(18, 2);
            modelBuilder.Entity<CreditCardStatement>().Property(x => x.Fees).HasPrecision(18, 2);
            modelBuilder.Entity<CreditCardStatement>().Property(x => x.RefundsAndCredits).HasPrecision(18, 2);
            modelBuilder.Entity<CreditCardStatement>().Property(x => x.OtherAdjustments).HasPrecision(18, 2);
            modelBuilder.Entity<CreditCardInstallmentPlan>().Property(x => x.ConvertedAmount).HasPrecision(18, 2);
            modelBuilder.Entity<CreditCardInstallmentPlan>().Property(x => x.MonthlyAmortization).HasPrecision(18, 2);
            modelBuilder.Entity<CreditCardInstallmentPlan>().Property(x => x.ProcessingFee).HasPrecision(18, 2);

            // One statement per cutoff date per card; overlapping periods are rejected by the statement handlers.
            modelBuilder.Entity<CreditCardStatement>()
                .HasIndex(x => new { x.CreditCardId, x.PeriodEndDate })
                .IsUnique();

            modelBuilder.Entity<CreditCardPayment>()
                .HasIndex(x => new { x.CreditCardId, x.PaymentDate });

            // Cleared by the statement delete handler before the statement is removed.
            modelBuilder.Entity<CreditCardPayment>()
                .HasOne(x => x.PaysStatement)
                .WithMany()
                .HasForeignKey(x => x.PaysStatementId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<CreditCardInstallmentPlan>()
                .HasOne(x => x.CreditCard)
                .WithMany(x => x.InstallmentPlans)
                .HasForeignKey(x => x.CreditCardId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<CreditCardInstallmentPlan>()
                .HasIndex(x => new { x.CreditCardId, x.ConversionDate });

            ConfigureDropDowns(modelBuilder);
            ConfigureLoans(modelBuilder);
            ConfigureLedger(modelBuilder);
            ConfigureSavedTransactions(modelBuilder);
            ConfigureInstallments(modelBuilder);

            ApplyOwnershipFilter<DropDownCategory>(modelBuilder);
            ApplyOwnershipFilter<DropDownDetail>(modelBuilder);
            ApplyOwnershipFilter<CreditCard>(modelBuilder);
            ApplyOwnershipFilter<CreditCardStatement>(modelBuilder);
            ApplyOwnershipFilter<CreditCardPayment>(modelBuilder);
            ApplyOwnershipFilter<CreditCardInstallmentPlan>(modelBuilder);
            ApplyOwnershipFilter<Loan>(modelBuilder);
            ApplyOwnershipFilter<LoanPayment>(modelBuilder);
            ApplyOwnershipFilter<LoanAdvanceDeduction>(modelBuilder);
            ApplyOwnershipFilter<LoanAdvanceAdjustment>(modelBuilder);
            ApplyOwnershipFilter<LedgerTransaction>(modelBuilder);
            ApplyOwnershipFilter<ScheduledPayment>(modelBuilder);
            ApplyOwnershipFilter<SavedTransaction>(modelBuilder);
            ApplyOwnershipFilter<LedgerInstallment>(modelBuilder);
        }

        private static void ConfigureLedger(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<LedgerTransaction>()
                .HasOne(x => x.TransactionCategory)
                .WithMany()
                .HasForeignKey(x => x.TransactionCategoryId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<ScheduledPayment>()
                .HasOne(x => x.TransactionCategory)
                .WithMany()
                .HasForeignKey(x => x.TransactionCategoryId)
                .OnDelete(DeleteBehavior.NoAction);

            ConfigureLegacyCategory<LedgerTransaction>(modelBuilder);
            ConfigureLegacyCategory<ScheduledPayment>(modelBuilder);

            modelBuilder.Entity<LedgerTransaction>()
                .HasOne(x => x.PaymentMethod)
                .WithMany()
                .HasForeignKey(x => x.PaymentMethodId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<LedgerTransaction>()
                .HasOne(x => x.ScheduledPayment)
                .WithMany(x => x.Transactions)
                .HasForeignKey(x => x.ScheduledPaymentId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<ScheduledPayment>()
                .HasOne(x => x.PaymentMethod)
                .WithMany()
                .HasForeignKey(x => x.PaymentMethodId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<LedgerTransaction>().Property(x => x.Amount).HasPrecision(18, 2);
            modelBuilder.Entity<ScheduledPayment>().Property(x => x.Amount).HasPrecision(18, 2);

            modelBuilder.Entity<LedgerTransaction>().HasIndex(x => new { x.CreatedBy, x.TransactionDate });

            // A schedule generates at most one row per billing date, even if the job runs twice.
            modelBuilder.Entity<LedgerTransaction>()
                .HasIndex(x => new { x.ScheduledPaymentId, x.ScheduledPeriodDate })
                .IsUnique()
                .HasFilter("[ScheduledPaymentId] IS NOT NULL AND [ScheduledPeriodDate] IS NOT NULL");

            // One Money Out row per loan payment.
            modelBuilder.Entity<LedgerTransaction>()
                .HasOne(x => x.LoanPayment)
                .WithMany()
                .HasForeignKey(x => x.LoanPaymentId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<LedgerTransaction>()
                .HasIndex(x => x.LoanPaymentId)
                .IsUnique()
                .HasFilter("[LoanPaymentId] IS NOT NULL");

            // A statement line can be imported only once per user.
            modelBuilder.Entity<LedgerTransaction>()
                .HasIndex(x => new { x.CreatedBy, x.ExternalReference })
                .IsUnique()
                .HasFilter("[ExternalReference] <> ''");
        }

        // The pre-tree category columns keep their names, foreign keys and indexes; only the C# names say "Legacy".
        private static void ConfigureLegacyCategory<TEntity>(ModelBuilder modelBuilder) where TEntity : class
        {
            modelBuilder.Entity<TEntity>().Property<Guid?>("LegacyCategoryId").HasColumnName("CategoryId");
            modelBuilder.Entity<TEntity>().Property<Guid?>("LegacyCategoryDetailId").HasColumnName("CategoryDetailId");

            modelBuilder.Entity<TEntity>()
                .HasOne<DropDownCategory>()
                .WithMany()
                .HasForeignKey("LegacyCategoryId")
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<TEntity>()
                .HasOne<DropDownDetail>()
                .WithMany()
                .HasForeignKey("LegacyCategoryDetailId")
                .OnDelete(DeleteBehavior.NoAction);
        }

        private static void ConfigureDropDowns(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<DropDownCategory>()
                .HasOne(x => x.ParentDropDownCategory)
                .WithMany()
                .HasForeignKey(x => x.ParentDropDownCategoryId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<DropDownDetail>()
                .HasOne(x => x.ParentDropDownDetail)
                .WithMany(x => x.ChildDropDownDetails)
                .HasForeignKey(x => x.ParentDropDownDetailId)
                .OnDelete(DeleteBehavior.NoAction);
        }

        private static void ConfigureSavedTransactions(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<SavedTransaction>()
                .HasOne(x => x.TransactionCategory)
                .WithMany()
                .HasForeignKey(x => x.TransactionCategoryId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<SavedTransaction>()
                .HasOne(x => x.PaymentMethod)
                .WithMany()
                .HasForeignKey(x => x.PaymentMethodId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<SavedTransaction>().Property(x => x.Amount).HasPrecision(18, 2);

            // Deleting a saved transaction keeps the rows added from it.
            modelBuilder.Entity<LedgerTransaction>()
                .HasOne<SavedTransaction>()
                .WithMany()
                .HasForeignKey(x => x.SavedTransactionId)
                .OnDelete(DeleteBehavior.SetNull);

            // A name is used once per user and type.
            modelBuilder.Entity<SavedTransaction>()
                .HasIndex(x => new { x.CreatedBy, x.TransactionType, x.Name })
                .IsUnique();
        }

        private static void ConfigureInstallments(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<LedgerInstallment>()
                .HasOne(x => x.TransactionCategory)
                .WithMany()
                .HasForeignKey(x => x.TransactionCategoryId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<LedgerInstallment>()
                .HasOne(x => x.PaymentMethod)
                .WithMany()
                .HasForeignKey(x => x.PaymentMethodId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<LedgerInstallment>().Property(x => x.MonthlyAmount).HasPrecision(18, 2);

            // The months are removed by the installment handlers before the installment itself.
            modelBuilder.Entity<LedgerTransaction>()
                .HasOne(x => x.LedgerInstallment)
                .WithMany(x => x.Transactions)
                .HasForeignKey(x => x.LedgerInstallmentId)
                .OnDelete(DeleteBehavior.NoAction);

            // Each month of an installment exists once.
            modelBuilder.Entity<LedgerTransaction>()
                .HasIndex(x => new { x.LedgerInstallmentId, x.InstallmentNumber })
                .IsUnique()
                .HasFilter("[LedgerInstallmentId] IS NOT NULL");
        }

        private static void ConfigureLoans(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Loan>()
                .HasOne(x => x.LoanType)
                .WithMany()
                .HasForeignKey(x => x.LoanTypeId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<LoanPayment>()
                .HasOne(x => x.Loan)
                .WithMany(x => x.Payments)
                .HasForeignKey(x => x.LoanId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<LoanAdvanceDeduction>()
                .HasOne(x => x.Loan)
                .WithMany(x => x.AdvanceDeductions)
                .HasForeignKey(x => x.LoanId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<LoanAdvanceAdjustment>()
                .HasOne(x => x.Loan)
                .WithMany(x => x.AdvanceAdjustments)
                .HasForeignKey(x => x.LoanId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Loan>().Property(x => x.TotalAmount).HasPrecision(18, 2);
            modelBuilder.Entity<Loan>().Property(x => x.MonthlyAmortization).HasPrecision(18, 2);
            modelBuilder.Entity<LoanPayment>().Property(x => x.Amount).HasPrecision(18, 2);
            modelBuilder.Entity<LoanPayment>().Property(x => x.AppliedAmount).HasPrecision(18, 2);
            modelBuilder.Entity<LoanPayment>().Property(x => x.AdvanceAmount).HasPrecision(18, 2);
            modelBuilder.Entity<LoanAdvanceDeduction>().Property(x => x.Amount).HasPrecision(18, 2);
            modelBuilder.Entity<LoanAdvanceAdjustment>().Property(x => x.Amount).HasPrecision(18, 2);

            modelBuilder.Entity<LoanPayment>().HasIndex(x => new { x.LoanId, x.PeriodNumber });
            modelBuilder.Entity<LoanAdvanceDeduction>().HasIndex(x => new { x.LoanId, x.PeriodNumber });
            modelBuilder.Entity<LoanAdvanceAdjustment>().HasIndex(x => new { x.LoanId, x.AdjustmentDate });
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            ApplyOwnershipRules();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            ApplyOwnershipRules();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        // Users see their own records plus seeded/system records. Applies to every query, including Find and Include.
        private void ApplyOwnershipFilter<TEntity>(ModelBuilder modelBuilder) where TEntity : class
        {
            modelBuilder.Entity<TEntity>().HasQueryFilter(x =>
                IsSystemOperation ||
                EF.Property<string>(x, OwnershipProperty) == CurrentUserEmail ||
                DataOwnership.SystemCreators.Contains(EF.Property<string>(x, OwnershipProperty)));
        }

        // CreatedBy is always set here from the signed-in user, never from the request, and never changes afterwards.
        // Seeded/system records can only be changed by the owner account; anyone else's records not at all.
        private void ApplyOwnershipRules()
        {
            if (ownershipContext.IsSystemOperation) return;

            var currentUserEmail = ownershipContext.CurrentUserEmail;

            foreach (var entry in ChangeTracker.Entries())
            {
                if (entry.Metadata.FindProperty(OwnershipProperty) == null) continue;

                var createdBy = entry.Property(OwnershipProperty);

                if (entry.State == EntityState.Added)
                {
                    createdBy.CurrentValue = currentUserEmail ?? throw new ForbidException();
                    continue;
                }

                if (entry.State != EntityState.Modified && entry.State != EntityState.Deleted) continue;

                var owner = (string?)createdBy.OriginalValue ?? string.Empty;
                var allowed = DataOwnership.SystemCreators.Contains(owner)
                    ? ownershipContext.IsOwner
                    : string.Equals(owner, currentUserEmail, StringComparison.OrdinalIgnoreCase);

                if (!allowed) throw new ForbidException();

                createdBy.CurrentValue = owner;
                createdBy.IsModified = false;
            }
        }
    }
}
