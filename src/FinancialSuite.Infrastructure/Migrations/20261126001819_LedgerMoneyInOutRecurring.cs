using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinancialSuite.Infrastructure.Migrations
{
    // Hand-adjusted after scaffolding: EF proposed renaming TermUnit to TransactionType and had no data steps.
    // This version keeps existing data valid: installment plans become recurring Money Out with an end date on their
    // last installment, CategoryId is filled from each row's subcategory before its foreign key is added, and the new
    // payment-method flags start as "used for both" (cards: money out only).
    /// <inheritdoc />
    public partial class LedgerMoneyInOutRecurring : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Installment plans -> recurring with an end date on the last installment (they were already monthly).
            migrationBuilder.Sql(
                "UPDATE ScheduledPayments SET EndDate = DATEADD(month, TermMonths - 1, StartDate), FrequencyUnit = 'Month', FrequencyInterval = 1 " +
                "WHERE ScheduleType = 'Installment' AND TermMonths IS NOT NULL;");

            migrationBuilder.DropColumn(
                name: "ScheduleType",
                table: "ScheduledPayments");

            migrationBuilder.DropColumn(
                name: "TermMonths",
                table: "ScheduledPayments");

            migrationBuilder.DropColumn(
                name: "TotalAmount",
                table: "ScheduledPayments");

            migrationBuilder.DropColumn(
                name: "TermUnit",
                table: "ScheduledPayments");

            // Every existing recurring payment is money out.
            migrationBuilder.AddColumn<string>(
                name: "TransactionType",
                table: "ScheduledPayments",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "Expense");

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryDetailId",
                table: "ScheduledPayments",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<Guid>(
                name: "CategoryId",
                table: "ScheduledPayments",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryDetailId",
                table: "LedgerTransactions",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<Guid>(
                name: "CategoryId",
                table: "LedgerTransactions",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            // The category is the subcategory's parent.
            migrationBuilder.Sql(
                "UPDATE x SET CategoryId = d.DropDownCategoryId FROM LedgerTransactions x JOIN DropDownDetails d ON d.DropDownDetailId = x.CategoryDetailId;");
            migrationBuilder.Sql(
                "UPDATE x SET CategoryId = d.DropDownCategoryId FROM ScheduledPayments x JOIN DropDownDetails d ON d.DropDownDetailId = x.CategoryDetailId;");

            migrationBuilder.AddColumn<bool>(
                name: "ForMoneyIn",
                table: "DropDownDetails",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "ForMoneyOut",
                table: "DropDownDetails",
                type: "bit",
                nullable: false,
                defaultValue: true);

            // Cards are only used to pay.
            migrationBuilder.Sql(
                "UPDATE d SET ForMoneyIn = 0 FROM DropDownDetails d JOIN DropDownCategories c ON c.DropDownCategoryId = d.DropDownCategoryId " +
                "WHERE c.Value = 'PaymentMethod' AND d.Code IN ('CREDIT_CARD', 'DEBIT_CARD');");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduledPayments_CategoryId",
                table: "ScheduledPayments",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_LedgerTransactions_CategoryId",
                table: "LedgerTransactions",
                column: "CategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_LedgerTransactions_DropDownCategories_CategoryId",
                table: "LedgerTransactions",
                column: "CategoryId",
                principalTable: "DropDownCategories",
                principalColumn: "DropDownCategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_ScheduledPayments_DropDownCategories_CategoryId",
                table: "ScheduledPayments",
                column: "CategoryId",
                principalTable: "DropDownCategories",
                principalColumn: "DropDownCategoryId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LedgerTransactions_DropDownCategories_CategoryId",
                table: "LedgerTransactions");

            migrationBuilder.DropForeignKey(
                name: "FK_ScheduledPayments_DropDownCategories_CategoryId",
                table: "ScheduledPayments");

            migrationBuilder.DropIndex(
                name: "IX_ScheduledPayments_CategoryId",
                table: "ScheduledPayments");

            migrationBuilder.DropIndex(
                name: "IX_LedgerTransactions_CategoryId",
                table: "LedgerTransactions");

            migrationBuilder.DropColumn(
                name: "CategoryId",
                table: "ScheduledPayments");

            migrationBuilder.DropColumn(
                name: "CategoryId",
                table: "LedgerTransactions");

            migrationBuilder.DropColumn(
                name: "ForMoneyIn",
                table: "DropDownDetails");

            migrationBuilder.DropColumn(
                name: "ForMoneyOut",
                table: "DropDownDetails");

            migrationBuilder.DropColumn(
                name: "TransactionType",
                table: "ScheduledPayments");

            // Rows without a subcategory cannot go back; this fails if any exist.
            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryDetailId",
                table: "ScheduledPayments",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryDetailId",
                table: "LedgerTransactions",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ScheduleType",
                table: "ScheduledPayments",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Recurring");

            migrationBuilder.AddColumn<int>(
                name: "TermMonths",
                table: "ScheduledPayments",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalAmount",
                table: "ScheduledPayments",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TermUnit",
                table: "ScheduledPayments",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");
        }
    }
}
