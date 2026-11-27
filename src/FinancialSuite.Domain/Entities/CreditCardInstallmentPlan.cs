using System.ComponentModel.DataAnnotations;

namespace FinancialSuite.Domain.Entities
{
    // Part of a card's existing balance converted into an installment plan. The conversion moves debt off the SOA into
    // an unbilled installment balance: it is a reclassification, never spending, a payment or a debt reduction.
    // Each monthly charge then moves its principal back onto the SOA; only its interest is new debt.
    public class CreditCardInstallmentPlan
    {
        [Key]
        public Guid CreditCardInstallmentPlanId { get; set; }
        public Guid CreditCardId { get; set; }
        // When the bank took the amount off the revolving balance. It counts toward the statement period whose cutoff
        // is the first on or after this date. On or before the card's initial balance date = already converted then.
        public DateOnly ConversionDate { get; set; }
        // Principal taken off the revolving balance.
        public decimal ConvertedAmount { get; set; }
        public int TermMonths { get; set; }
        // Charged to the SOA each month: principal plus any interest or add-on charge.
        public decimal MonthlyAmortization { get; set; }
        // One-off fee charged with the first installment.
        public decimal ProcessingFee { get; set; }
        // Date of the first monthly charge; later charges fall on the same day of each following month.
        public DateOnly FirstBillingDate { get; set; }
        // Set when the plan was paid off early: the principal not yet billed is charged to the SOA on this date.
        public DateOnly? PreTerminationDate { get; set; }
        [MaxLength(100)]
        public string Reference { get; set; } = string.Empty;
        [MaxLength(1000)]
        public string Notes { get; set; } = string.Empty;
        [MaxLength(100)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime DateCreated { get; set; }
        [MaxLength(100)]
        public string UpdatedBy { get; set; } = string.Empty;
        public DateTime DateUpdated { get; set; }
        public CreditCard? CreditCard { get; set; }
    }
}
