namespace FinancialSuite.Application.LedgerTransaction.Dtos
{
    // Everything the ledger forms need for their dropdowns, already split by Money In / Money Out.
    public class LedgerOptionsDto
    {
        public List<LedgerOptionDto> MoneyInPaymentMethods { get; set; } = new List<LedgerOptionDto>();
        public List<LedgerOptionDto> MoneyOutPaymentMethods { get; set; } = new List<LedgerOptionDto>();
        public List<LedgerCategoryOptionDto> IncomeCategories { get; set; } = new List<LedgerCategoryOptionDto>();
        public List<LedgerCategoryOptionDto> ExpenseCategories { get; set; } = new List<LedgerCategoryOptionDto>();
    }

    public class LedgerOptionDto
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }

    public class LedgerCategoryOptionDto
    {
        public Guid CategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        // Empty when the category has no subcategories (then none is required).
        public List<LedgerOptionDto> Subcategories { get; set; } = new List<LedgerOptionDto>();
    }
}
