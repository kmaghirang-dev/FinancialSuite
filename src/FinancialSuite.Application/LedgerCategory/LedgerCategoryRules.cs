using System.Text.RegularExpressions;
using FinancialSuite.Application.LedgerTransaction.Calculations;
using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Entities;
using FinancialSuite.Domain.Exceptions;

namespace FinancialSuite.Application.LedgerCategory
{
    internal static partial class LedgerCategoryRules
    {
        public static DropDownDetail Root(List<DropDownDetail> tree, string transactionType)
            => tree.FirstOrDefault(x => x.ParentDropDownDetailId == null &&
                                        x.Code == TransactionTypeCodes.ToCode(transactionType) &&
                                        x.DropDownCategory?.Value == DropDownCategoryValues.TransactionType)
               ?? throw new ConflictException("The ledger categories are not set up yet; restart the API so the seeder adds them.");

        public static DropDownDetail Node(List<DropDownDetail> tree, Guid id)
        {
            var node = tree.FirstOrDefault(x => x.DropDownDetailId == id);
            if (node == null || node.DropDownCategory?.Value != DropDownCategoryValues.TransactionCategory)
                throw new NotFoundException("LedgerCategory", id.ToString());
            return node;
        }

        // The parent for a new or moved category: the type's root when none is given, else a category of the same type.
        public static DropDownDetail Parent(List<DropDownDetail> tree, string transactionType, Guid? parentId)
        {
            var root = Root(tree, transactionType);
            if (parentId == null || parentId == root.DropDownDetailId) return root;

            var parent = Node(tree, parentId.Value);
            if (LedgerCategoryTree.TypeOf(parent) != transactionType)
                throw new ConflictException($"'{LedgerCategoryTree.Path(parent)}' is not a {Label(transactionType)} category.");
            return parent;
        }

        public static void EnsureUniqueName(DropDownDetail parent, string name, Guid? exceptId)
        {
            if (parent.ChildDropDownDetails.Any(x => x.DropDownDetailId != exceptId && string.Equals(x.DisplayValue.Trim(), name, StringComparison.OrdinalIgnoreCase)))
                throw new ConflictException($"'{name}' already exists here.");
        }

        // A stable code from the name ("Food & Dining" -> "FOOD_DINING"), made unique among its siblings.
        public static string NewCode(DropDownDetail parent, string name)
        {
            var baseCode = NonCode().Replace(name.ToUpperInvariant(), "_").Trim('_');
            if (baseCode.Length == 0) baseCode = "CATEGORY";
            if (baseCode.Length > 90) baseCode = baseCode[..90];

            var code = baseCode;
            for (var n = 2; parent.ChildDropDownDetails.Any(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase)); n++)
                code = $"{baseCode}_{n}";
            return code;
        }

        public static string Label(string transactionType) => transactionType == LedgerTransactionTypes.Income ? "money in" : "money out";

        [GeneratedRegex("[^A-Z0-9]+")]
        private static partial Regex NonCode();
    }
}
