namespace FinancialSuite.Application.LedgerTransaction.Dtos
{
    // Everything the ledger forms need for their dropdowns, already split by Money In / Money Out.
    public class LedgerOptionsDto
    {
        public List<LedgerOptionDto> MoneyInPaymentMethods { get; set; } = new List<LedgerOptionDto>();
        public List<LedgerOptionDto> MoneyOutPaymentMethods { get; set; } = new List<LedgerOptionDto>();
        // Active category trees (top-level categories with their active children, any depth).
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
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        // "Bills › Electricity".
        public string Path { get; set; } = string.Empty;
        // Empty = a category that can be chosen; otherwise one of its children must be.
        public List<LedgerCategoryOptionDto> Children { get; set; } = new List<LedgerCategoryOptionDto>();
    }
}
