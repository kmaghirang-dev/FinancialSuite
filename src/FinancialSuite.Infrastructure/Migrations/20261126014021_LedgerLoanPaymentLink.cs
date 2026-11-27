using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinancialSuite.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LedgerLoanPaymentLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "LoanPaymentId",
                table: "LedgerTransactions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_LedgerTransactions_LoanPaymentId",
                table: "LedgerTransactions",
                column: "LoanPaymentId",
                unique: true,
                filter: "[LoanPaymentId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_LedgerTransactions_LoanPayments_LoanPaymentId",
                table: "LedgerTransactions",
                column: "LoanPaymentId",
                principalTable: "LoanPayments",
                principalColumn: "LoanPaymentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LedgerTransactions_LoanPayments_LoanPaymentId",
                table: "LedgerTransactions");

            migrationBuilder.DropIndex(
                name: "IX_LedgerTransactions_LoanPaymentId",
                table: "LedgerTransactions");

            migrationBuilder.DropColumn(
                name: "LoanPaymentId",
                table: "LedgerTransactions");
        }
    }
}
