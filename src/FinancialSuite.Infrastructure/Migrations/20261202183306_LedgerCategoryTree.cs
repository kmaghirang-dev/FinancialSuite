using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinancialSuite.Infrastructure.Migrations
{
    // Moves the ledger categories into a ParentDropDownDetailId tree (BusinessLedger's structure, to any depth) and adds
    // Saved Transactions. No id changes and nothing is deleted:
    //   - each "Expense.X" / "Income.X" list becomes a top-level node of TransactionCategory with the SAME id, under
    //     Money Out / Money In;
    //   - each subcategory row stays the same row (same id); only its list changes and its parent becomes its category;
    //   - every transaction / recurring payment gets TransactionCategoryId = its subcategory id, or its category id when
    //     it had none - the very ids it already referenced.
    // The old CategoryId / CategoryDetailId columns and the old lists are kept (lists inactive) for verification and
    // rollback. The whole migration runs in one transaction and THROWs (rolling everything back) if any row fails to map.
    public partial class LedgerCategoryTree : Migration
    {
        // Used only when the lists / roots do not exist yet (they are looked up by Value / Code first).
        private const string TypeListId = "B3E1C6A0-6D1F-4C55-8E0A-1F2B3C4D5E01";
        private const string CategoryListId = "B3E1C6A0-6D1F-4C55-8E0A-1F2B3C4D5E02";
        private const string MoneyInId = "B3E1C6A0-6D1F-4C55-8E0A-1F2B3C4D5E03";
        private const string MoneyOutId = "B3E1C6A0-6D1F-4C55-8E0A-1F2B3C4D5E04";

        private const string Lists = @"
DECLARE @now datetime2 = SYSDATETIME();
DECLARE @typeList uniqueidentifier = (SELECT TOP 1 DropDownCategoryId FROM DropDownCategories WHERE Value = 'TransactionType');
DECLARE @categoryList uniqueidentifier = (SELECT TOP 1 DropDownCategoryId FROM DropDownCategories WHERE Value = 'TransactionCategory');
";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryId",
                table: "ScheduledPayments",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<Guid>(
                name: "TransactionCategoryId",
                table: "ScheduledPayments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryId",
                table: "LedgerTransactions",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<Guid>(
                name: "TransactionCategoryId",
                table: "LedgerTransactions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ParentDropDownDetailId",
                table: "DropDownDetails",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ParentDropDownCategoryId",
                table: "DropDownCategories",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql(Lists + $@"
-- Lists and roots (the seeder finds these by Value / Code and adds nothing twice).
IF @typeList IS NULL
BEGIN
    SET @typeList = '{TypeListId}';
    INSERT INTO DropDownCategories (DropDownCategoryId, Value, CreatedBy, DateCreated, UpdatedBy, DateUpdated, IsActive, ParentDropDownCategoryId)
    VALUES (@typeList, 'TransactionType', 'Seeder', @now, '', @now, 1, NULL);
END;
IF @categoryList IS NULL
BEGIN
    SET @categoryList = '{CategoryListId}';
    INSERT INTO DropDownCategories (DropDownCategoryId, Value, CreatedBy, DateCreated, UpdatedBy, DateUpdated, IsActive, ParentDropDownCategoryId)
    VALUES (@categoryList, 'TransactionCategory', 'Seeder', @now, '', @now, 1, @typeList);
END;
UPDATE DropDownCategories SET ParentDropDownCategoryId = @typeList WHERE DropDownCategoryId = @categoryList;

DECLARE @moneyIn uniqueidentifier = (SELECT TOP 1 DropDownDetailId FROM DropDownDetails WHERE DropDownCategoryId = @typeList AND Code = 'MONEY_IN' AND ParentDropDownDetailId IS NULL);
DECLARE @moneyOut uniqueidentifier = (SELECT TOP 1 DropDownDetailId FROM DropDownDetails WHERE DropDownCategoryId = @typeList AND Code = 'MONEY_OUT' AND ParentDropDownDetailId IS NULL);
IF @moneyIn IS NULL
BEGIN
    SET @moneyIn = '{MoneyInId}';
    INSERT INTO DropDownDetails (DropDownDetailId, DropDownCategoryId, ParentDropDownDetailId, Code, DisplayValue, CreatedBy, DateCreated, UpdatedBy, DateUpdated, IsActive, SupportsAutoDeduction, ForMoneyIn, ForMoneyOut)
    VALUES (@moneyIn, @typeList, NULL, 'MONEY_IN', 'Money In', 'Seeder', @now, '', @now, 1, 0, 1, 1);
END;
IF @moneyOut IS NULL
BEGIN
    SET @moneyOut = '{MoneyOutId}';
    INSERT INTO DropDownDetails (DropDownDetailId, DropDownCategoryId, ParentDropDownDetailId, Code, DisplayValue, CreatedBy, DateCreated, UpdatedBy, DateUpdated, IsActive, SupportsAutoDeduction, ForMoneyIn, ForMoneyOut)
    VALUES (@moneyOut, @typeList, NULL, 'MONEY_OUT', 'Money Out', 'Seeder', @now, '', @now, 1, 0, 1, 1);
END;

-- 1. Each old category list becomes a top-level node with the same id (name, owner, dates and active state kept).
--    Code from the name, as the seeder expects: 'Food & Dining' -> 'FOOD_DINING'.
INSERT INTO DropDownDetails (DropDownDetailId, DropDownCategoryId, ParentDropDownDetailId, Code, DisplayValue, CreatedBy, DateCreated, UpdatedBy, DateUpdated, IsActive, SupportsAutoDeduction, ForMoneyIn, ForMoneyOut)
SELECT c.DropDownCategoryId, @categoryList,
       CASE WHEN c.Value LIKE 'Income.%' THEN @moneyIn ELSE @moneyOut END,
       UPPER(REPLACE(REPLACE(REPLACE(REPLACE(x.Name, ' & ', '_'), ' ', '_'), '-', '_'), '/', '_')),
       x.Name, c.CreatedBy, c.DateCreated, c.UpdatedBy, c.DateUpdated, c.IsActive, 0, 1, 1
FROM DropDownCategories c
CROSS APPLY (SELECT SUBSTRING(c.Value, CHARINDEX('.', c.Value) + 1, 100) AS Name) x
WHERE (c.Value LIKE 'Expense.%' OR c.Value LIKE 'Income.%')
  AND NOT EXISTS (SELECT 1 FROM DropDownDetails d WHERE d.DropDownDetailId = c.DropDownCategoryId);

-- 2. Subcategories (same rows, same ids) move under their category.
UPDATE d SET d.ParentDropDownDetailId = d.DropDownCategoryId, d.DropDownCategoryId = @categoryList
FROM DropDownDetails d
JOIN DropDownCategories c ON c.DropDownCategoryId = d.DropDownCategoryId
WHERE c.Value LIKE 'Expense.%' OR c.Value LIKE 'Income.%';

-- 3. Rows point at the node they already used.
UPDATE LedgerTransactions SET TransactionCategoryId = COALESCE(CategoryDetailId, CategoryId);
UPDATE ScheduledPayments SET TransactionCategoryId = COALESCE(CategoryDetailId, CategoryId);

-- 4. The old lists are kept (still referenced by the legacy columns) but no longer offered.
UPDATE DropDownCategories SET IsActive = 0 WHERE Value LIKE 'Expense.%' OR Value LIKE 'Income.%';

-- 5. Verify; any failure rolls the whole migration back.
IF EXISTS (SELECT 1 FROM LedgerTransactions t LEFT JOIN DropDownDetails n ON n.DropDownDetailId = t.TransactionCategoryId
           WHERE n.DropDownDetailId IS NULL OR n.DropDownCategoryId <> @categoryList
              OR NOT (n.DropDownDetailId = t.CategoryId OR n.ParentDropDownDetailId = t.CategoryId))
    THROW 50001, 'LedgerCategoryTree: a ledger transaction could not be mapped to its category node.', 1;
IF EXISTS (SELECT 1 FROM ScheduledPayments t LEFT JOIN DropDownDetails n ON n.DropDownDetailId = t.TransactionCategoryId
           WHERE n.DropDownDetailId IS NULL OR n.DropDownCategoryId <> @categoryList
              OR NOT (n.DropDownDetailId = t.CategoryId OR n.ParentDropDownDetailId = t.CategoryId))
    THROW 50002, 'LedgerCategoryTree: a recurring payment could not be mapped to its category node.', 1;
IF EXISTS (SELECT 1 FROM DropDownDetails n LEFT JOIN DropDownDetails p ON p.DropDownDetailId = n.ParentDropDownDetailId
           WHERE n.DropDownCategoryId = @categoryList AND (p.DropDownDetailId IS NULL OR p.DropDownCategoryId NOT IN (@typeList, @categoryList)))
    THROW 50003, 'LedgerCategoryTree: a category node has no valid parent.', 1;
");

            migrationBuilder.AlterColumn<Guid>(
                name: "TransactionCategoryId",
                table: "ScheduledPayments",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "TransactionCategoryId",
                table: "LedgerTransactions",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "SavedTransactions",
                columns: table => new
                {
                    SavedTransactionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TransactionType = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    TransactionCategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PaymentMethodId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Remarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DateCreated = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DateUpdated = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SavedTransactions", x => x.SavedTransactionId);
                    table.ForeignKey(
                        name: "FK_SavedTransactions_DropDownDetails_PaymentMethodId",
                        column: x => x.PaymentMethodId,
                        principalTable: "DropDownDetails",
                        principalColumn: "DropDownDetailId");
                    table.ForeignKey(
                        name: "FK_SavedTransactions_DropDownDetails_TransactionCategoryId",
                        column: x => x.TransactionCategoryId,
                        principalTable: "DropDownDetails",
                        principalColumn: "DropDownDetailId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ScheduledPayments_TransactionCategoryId",
                table: "ScheduledPayments",
                column: "TransactionCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_LedgerTransactions_TransactionCategoryId",
                table: "LedgerTransactions",
                column: "TransactionCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_DropDownDetails_ParentDropDownDetailId",
                table: "DropDownDetails",
                column: "ParentDropDownDetailId");

            migrationBuilder.CreateIndex(
                name: "IX_DropDownCategories_ParentDropDownCategoryId",
                table: "DropDownCategories",
                column: "ParentDropDownCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_SavedTransactions_CreatedBy_TransactionType_Name",
                table: "SavedTransactions",
                columns: new[] { "CreatedBy", "TransactionType", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SavedTransactions_PaymentMethodId",
                table: "SavedTransactions",
                column: "PaymentMethodId");

            migrationBuilder.CreateIndex(
                name: "IX_SavedTransactions_TransactionCategoryId",
                table: "SavedTransactions",
                column: "TransactionCategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_DropDownCategories_DropDownCategories_ParentDropDownCategoryId",
                table: "DropDownCategories",
                column: "ParentDropDownCategoryId",
                principalTable: "DropDownCategories",
                principalColumn: "DropDownCategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_DropDownDetails_DropDownDetails_ParentDropDownDetailId",
                table: "DropDownDetails",
                column: "ParentDropDownDetailId",
                principalTable: "DropDownDetails",
                principalColumn: "DropDownDetailId");

            migrationBuilder.AddForeignKey(
                name: "FK_LedgerTransactions_DropDownDetails_TransactionCategoryId",
                table: "LedgerTransactions",
                column: "TransactionCategoryId",
                principalTable: "DropDownDetails",
                principalColumn: "DropDownDetailId");

            migrationBuilder.AddForeignKey(
                name: "FK_ScheduledPayments_DropDownDetails_TransactionCategoryId",
                table: "ScheduledPayments",
                column: "TransactionCategoryId",
                principalTable: "DropDownDetails",
                principalColumn: "DropDownDetailId");
        }

        // Puts the old structure back from the CURRENT tree (so category changes made since are kept): renames and
        // active state go back to the old lists, new top-level categories get an old-style list, and the legacy columns
        // are refilled from TransactionCategoryId. Categories deeper than category > subcategory cannot be represented
        // in the old structure; then it stops and the pre-migration backup must be restored instead.
        // Saved transactions are dropped: export them first (they are templates only, no transaction links to them).
        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DropDownCategories_DropDownCategories_ParentDropDownCategoryId",
                table: "DropDownCategories");

            migrationBuilder.DropForeignKey(
                name: "FK_DropDownDetails_DropDownDetails_ParentDropDownDetailId",
                table: "DropDownDetails");

            migrationBuilder.DropForeignKey(
                name: "FK_LedgerTransactions_DropDownDetails_TransactionCategoryId",
                table: "LedgerTransactions");

            migrationBuilder.DropForeignKey(
                name: "FK_ScheduledPayments_DropDownDetails_TransactionCategoryId",
                table: "ScheduledPayments");

            migrationBuilder.DropTable(
                name: "SavedTransactions");

            migrationBuilder.Sql(Lists + @"
IF EXISTS (SELECT 1 FROM DropDownDetails n
           JOIN DropDownDetails p ON p.DropDownDetailId = n.ParentDropDownDetailId
           JOIN DropDownDetails g ON g.DropDownDetailId = p.ParentDropDownDetailId
           WHERE n.DropDownCategoryId = @categoryList AND p.DropDownCategoryId = @categoryList AND g.DropDownCategoryId = @categoryList)
    THROW 50011, 'LedgerCategoryTree Down: categories deeper than category > subcategory exist; restore the pre-migration backup instead.', 1;

-- Top-level nodes (parent is Money In / Money Out).
DECLARE @top TABLE (Id uniqueidentifier PRIMARY KEY, Prefix nvarchar(10));
INSERT INTO @top (Id, Prefix)
SELECT n.DropDownDetailId, CASE WHEN r.Code = 'MONEY_IN' THEN 'Income.' ELSE 'Expense.' END
FROM DropDownDetails n JOIN DropDownDetails r ON r.DropDownDetailId = n.ParentDropDownDetailId
WHERE n.DropDownCategoryId = @categoryList AND r.DropDownCategoryId = @typeList;

-- New top-level categories get an old-style list; existing lists take the current name and state.
INSERT INTO DropDownCategories (DropDownCategoryId, Value, CreatedBy, DateCreated, UpdatedBy, DateUpdated, IsActive)
SELECT n.DropDownDetailId, LEFT(t.Prefix + n.DisplayValue, 100), n.CreatedBy, n.DateCreated, n.UpdatedBy, n.DateUpdated, n.IsActive
FROM @top t JOIN DropDownDetails n ON n.DropDownDetailId = t.Id
WHERE NOT EXISTS (SELECT 1 FROM DropDownCategories c WHERE c.DropDownCategoryId = t.Id);
UPDATE c SET c.Value = LEFT(t.Prefix + n.DisplayValue, 100), c.IsActive = n.IsActive
FROM DropDownCategories c JOIN @top t ON t.Id = c.DropDownCategoryId JOIN DropDownDetails n ON n.DropDownDetailId = t.Id;

-- Legacy columns from the current node.
UPDATE x SET x.CategoryId = CASE WHEN t.Id IS NOT NULL THEN n.DropDownDetailId ELSE n.ParentDropDownDetailId END,
             x.CategoryDetailId = CASE WHEN t.Id IS NOT NULL THEN NULL ELSE n.DropDownDetailId END
FROM LedgerTransactions x JOIN DropDownDetails n ON n.DropDownDetailId = x.TransactionCategoryId LEFT JOIN @top t ON t.Id = n.DropDownDetailId;
UPDATE x SET x.CategoryId = CASE WHEN t.Id IS NOT NULL THEN n.DropDownDetailId ELSE n.ParentDropDownDetailId END,
             x.CategoryDetailId = CASE WHEN t.Id IS NOT NULL THEN NULL ELSE n.DropDownDetailId END
FROM ScheduledPayments x JOIN DropDownDetails n ON n.DropDownDetailId = x.TransactionCategoryId LEFT JOIN @top t ON t.Id = n.DropDownDetailId;

-- Subcategories go back to their category's list; then the tree's own rows are removed.
UPDATE n SET n.DropDownCategoryId = n.ParentDropDownDetailId, n.ParentDropDownDetailId = NULL
FROM DropDownDetails n JOIN @top t ON t.Id = n.ParentDropDownDetailId
WHERE n.DropDownCategoryId = @categoryList;
DELETE FROM DropDownDetails WHERE DropDownCategoryId = @categoryList;
DELETE FROM DropDownDetails WHERE DropDownCategoryId = @typeList;
DELETE FROM DropDownCategories WHERE DropDownCategoryId IN (@categoryList, @typeList);

IF EXISTS (SELECT 1 FROM LedgerTransactions WHERE CategoryId IS NULL) OR EXISTS (SELECT 1 FROM ScheduledPayments WHERE CategoryId IS NULL)
    THROW 50012, 'LedgerCategoryTree Down: a row has no category; restore the pre-migration backup instead.', 1;
");

            migrationBuilder.DropIndex(
                name: "IX_ScheduledPayments_TransactionCategoryId",
                table: "ScheduledPayments");

            migrationBuilder.DropIndex(
                name: "IX_LedgerTransactions_TransactionCategoryId",
                table: "LedgerTransactions");

            migrationBuilder.DropIndex(
                name: "IX_DropDownDetails_ParentDropDownDetailId",
                table: "DropDownDetails");

            migrationBuilder.DropIndex(
                name: "IX_DropDownCategories_ParentDropDownCategoryId",
                table: "DropDownCategories");

            migrationBuilder.DropColumn(
                name: "TransactionCategoryId",
                table: "ScheduledPayments");

            migrationBuilder.DropColumn(
                name: "TransactionCategoryId",
                table: "LedgerTransactions");

            migrationBuilder.DropColumn(
                name: "ParentDropDownDetailId",
                table: "DropDownDetails");

            migrationBuilder.DropColumn(
                name: "ParentDropDownCategoryId",
                table: "DropDownCategories");

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryId",
                table: "ScheduledPayments",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryId",
                table: "LedgerTransactions",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);
        }
    }
}
