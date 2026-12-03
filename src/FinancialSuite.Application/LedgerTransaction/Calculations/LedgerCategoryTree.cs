using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Entities;

namespace FinancialSuite.Application.LedgerTransaction.Calculations
{
    // Reads the ledger category tree through DropDownDetail.ParentDropDownDetail. The repositories load the whole tree
    // into the context, so every node's parent chain is available; a missing link simply ends the walk.
    //
    // Money Out (TransactionType)          <- root, no parent
    //   Bills (top-level category)         <- "Category" in reports and lists
    //     Electricity                      <- "Subcategory" (everything below the top level, joined with " › ")
    public static class LedgerCategoryTree
    {
        public const string Separator = " › ";
        // A broken (cyclic) chain stops here instead of looping forever.
        private const int MaxDepth = 64;

        // Ancestors from the root down to the node itself.
        public static List<DropDownDetail> Chain(DropDownDetail node)
        {
            var chain = new List<DropDownDetail>();
            for (var current = node; current != null && chain.Count < MaxDepth; current = current.ParentDropDownDetail)
                chain.Insert(0, current);
            return chain;
        }

        // Income / Expense for a category node, or null when the node is not under Money In / Money Out.
        public static string? TypeOf(DropDownDetail? node)
        {
            if (node?.ParentDropDownDetail == null) return null;
            var root = Chain(node)[0];
            return root.ParentDropDownDetailId == null ? TransactionTypeCodes.ToTransactionType(root.Code) : null;
        }

        // The category directly under Money In / Money Out.
        public static DropDownDetail? TopLevel(DropDownDetail? node)
        {
            if (node == null) return null;
            var chain = Chain(node);
            return chain.Count >= 2 ? chain[1] : null;
        }

        // "Bills › Electricity" (without the Money In / Money Out root).
        public static string Path(DropDownDetail? node)
            => node == null ? string.Empty : string.Join(Separator, Chain(node).Skip(1).Select(x => x.DisplayValue));

        // "Electricity" for Bills › Electricity; empty for a top-level category.
        public static string PathBelowTop(DropDownDetail? node)
            => node == null ? string.Empty : string.Join(Separator, Chain(node).Skip(2).Select(x => x.DisplayValue));

        // A transaction must use a node with no active children (as it once had to pick a subcategory when one existed).
        public static bool HasActiveChildren(DropDownDetail node) => node.ChildDropDownDetails.Any(x => x.IsActive);

        public static bool IsDescendantOrSelf(DropDownDetail node, Guid ancestorId)
            => Chain(node).Any(x => x.DropDownDetailId == ancestorId);

        // The node and everything below it.
        public static IEnumerable<DropDownDetail> Subtree(DropDownDetail node)
        {
            var stack = new Stack<DropDownDetail>();
            stack.Push(node);
            var seen = new HashSet<Guid>();
            while (stack.Count > 0)
            {
                var current = stack.Pop();
                if (!seen.Add(current.DropDownDetailId)) continue;
                yield return current;
                foreach (var child in current.ChildDropDownDetails) stack.Push(child);
            }
        }

        // Fills the category fields every ledger DTO shares. With a two-level tree these are exactly the values the
        // pre-tree API returned: CategoryId = the old category list's id, CategoryDetailId = the old subcategory's id.
        public static void Describe(ILedgerCategoryFields dto, DropDownDetail? node)
        {
            var top = TopLevel(node);
            dto.CategoryId = top?.DropDownDetailId ?? Guid.Empty;
            dto.CategoryName = top?.DisplayValue ?? string.Empty;
            dto.CategoryDetailId = node != null && top != null && node.DropDownDetailId != top.DropDownDetailId ? node.DropDownDetailId : null;
            dto.CategoryDetailName = PathBelowTop(node);
            dto.CategoryPath = Path(node);
        }
    }

    // Category fields shared by transaction, recurring payment and saved transaction DTOs.
    public interface ILedgerCategoryFields
    {
        Guid TransactionCategoryId { get; set; }
        // Top-level category.
        Guid CategoryId { get; set; }
        string CategoryName { get; set; }
        // The chosen node when it is below the top level; null when the top-level category itself was chosen.
        Guid? CategoryDetailId { get; set; }
        // Path below the top level ("Electricity", "Utilities › Electricity").
        string CategoryDetailName { get; set; }
        // Full path ("Bills › Electricity").
        string CategoryPath { get; set; }
    }
}
