namespace FinancialSuite.Application.LedgerCategory
{
    public class LedgerCategoryTreeDto
    {
        public List<LedgerCategoryNodeDto> IncomeCategories { get; set; } = new List<LedgerCategoryNodeDto>();
        public List<LedgerCategoryNodeDto> ExpenseCategories { get; set; } = new List<LedgerCategoryNodeDto>();
    }

    public class LedgerCategoryNodeDto
    {
        public Guid Id { get; set; }
        // Null for a top-level category (its parent is Money In / Money Out).
        public Guid? ParentId { get; set; }
        public string TransactionType { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public int Depth { get; set; }
        public bool IsActive { get; set; }
        // Added by the seeder (only the owner account can change these).
        public bool IsSystem { get; set; }
        // Transactions, recurring payments and saved transactions (of every user) that use this category directly.
        public int UsageCount { get; set; }
        public List<LedgerCategoryNodeDto> Children { get; set; } = new List<LedgerCategoryNodeDto>();
    }
}
