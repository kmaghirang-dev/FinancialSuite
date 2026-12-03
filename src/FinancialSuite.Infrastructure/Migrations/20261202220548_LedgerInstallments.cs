using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinancialSuite.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LedgerInstallments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "InstallmentNumber",
                table: "LedgerTransactions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LedgerInstallmentId",
                table: "LedgerTransactions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "LedgerInstallments",
                columns: table => new
                {
                    LedgerInstallmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TransactionType = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TransactionCategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PaymentMethodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FirstDueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    TermMonths = table.Column<int>(type: "int", nullable: false),
                    MonthlyAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Remarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DateCreated = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DateUpdated = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LedgerInstallments", x => x.LedgerInstallmentId);
                    table.ForeignKey(
                        name: "FK_LedgerInstallments_DropDownDetails_PaymentMethodId",
                        column: x => x.PaymentMethodId,
                        principalTable: "DropDownDetails",
                        principalColumn: "DropDownDetailId");
                    table.ForeignKey(
                        name: "FK_LedgerInstallments_DropDownDetails_TransactionCategoryId",
                        column: x => x.TransactionCategoryId,
                        principalTable: "DropDownDetails",
                        principalColumn: "DropDownDetailId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_LedgerTransactions_LedgerInstallmentId_InstallmentNumber",
                table: "LedgerTransactions",
                columns: new[] { "LedgerInstallmentId", "InstallmentNumber" },
                unique: true,
                filter: "[LedgerInstallmentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LedgerInstallments_PaymentMethodId",
                table: "LedgerInstallments",
                column: "PaymentMethodId");

            migrationBuilder.CreateIndex(
                name: "IX_LedgerInstallments_TransactionCategoryId",
                table: "LedgerInstallments",
                column: "TransactionCategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_LedgerTransactions_LedgerInstallments_LedgerInstallmentId",
                table: "LedgerTransactions",
                column: "LedgerInstallmentId",
                principalTable: "LedgerInstallments",
                principalColumn: "LedgerInstallmentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LedgerTransactions_LedgerInstallments_LedgerInstallmentId",
                table: "LedgerTransactions");

            migrationBuilder.DropTable(
                name: "LedgerInstallments");

            migrationBuilder.DropIndex(
                name: "IX_LedgerTransactions_LedgerInstallmentId_InstallmentNumber",
                table: "LedgerTransactions");

            migrationBuilder.DropColumn(
                name: "InstallmentNumber",
                table: "LedgerTransactions");

            migrationBuilder.DropColumn(
                name: "LedgerInstallmentId",
                table: "LedgerTransactions");
        }
    }
}
