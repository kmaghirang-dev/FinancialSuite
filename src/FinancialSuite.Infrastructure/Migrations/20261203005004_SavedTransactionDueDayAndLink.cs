using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinancialSuite.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SavedTransactionDueDayAndLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DueDay",
                table: "SavedTransactions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SavedTransactionId",
                table: "LedgerTransactions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_LedgerTransactions_SavedTransactionId",
                table: "LedgerTransactions",
                column: "SavedTransactionId");

            migrationBuilder.AddForeignKey(
                name: "FK_LedgerTransactions_SavedTransactions_SavedTransactionId",
                table: "LedgerTransactions",
                column: "SavedTransactionId",
                principalTable: "SavedTransactions",
                principalColumn: "SavedTransactionId",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LedgerTransactions_SavedTransactions_SavedTransactionId",
                table: "LedgerTransactions");

            migrationBuilder.DropIndex(
                name: "IX_LedgerTransactions_SavedTransactionId",
                table: "LedgerTransactions");

            migrationBuilder.DropColumn(
                name: "DueDay",
                table: "SavedTransactions");

            migrationBuilder.DropColumn(
                name: "SavedTransactionId",
                table: "LedgerTransactions");
        }
    }
}
