using FinancialSuite.Domain.Constants;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.DropDownCategory
{
    // Protects the lists the app looks up by name (as BusinessLedger does), keeps the ledger category tree out of the
    // generic dropdown admin, and turns "still in use" into a clear 409 instead of a database error.
    internal static class DropDownGuard
    {
        private const string TreeMessage = "Ledger categories are managed in Ledger › Categories.";

        public static void EnsureCanRename(Domain.Entities.DropDownCategory list, string newValue)
        {
            if (string.Equals(list.Value, newValue, StringComparison.Ordinal)) return;
            if (DropDownCategoryValues.SystemCategories.Contains(list.Value))
                throw new ConflictException($"'{list.Value}' is used by the app and cannot be renamed.");
            if (DropDownCategoryValues.IsLegacyLedgerCategory(list.Value))
                throw new ConflictException($"'{list.Value}' is kept for the old category data and cannot be renamed. {TreeMessage}");
        }

        public static void EnsureCanToggleOrDelete(Domain.Entities.DropDownCategory list)
        {
            if (DropDownCategoryValues.SystemCategories.Contains(list.Value))
                throw new ConflictException($"'{list.Value}' is used by the app and cannot be disabled or deleted.");
            if (DropDownCategoryValues.IsLegacyLedgerCategory(list.Value))
                throw new ConflictException($"'{list.Value}' is kept for the old category data. {TreeMessage}");
        }

        public static void EnsureNotTree(Domain.Entities.DropDownCategory list)
        {
            if (DropDownCategoryValues.TreeCategories.Contains(list.Value) || DropDownCategoryValues.IsLegacyLedgerCategory(list.Value))
                throw new ConflictException(TreeMessage);
        }

        public static async Task EnsureNotInUseAsync(IDropDownDetailsRepository repository, IEnumerable<Guid> detailIds, Guid? listId = null)
        {
            if (await repository.IsInUseAsync(detailIds.ToList(), listId))
                throw new ConflictException("This value is used by existing records. Disable it instead.");
        }
    }
}
