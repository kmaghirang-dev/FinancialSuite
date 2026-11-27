using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinancialSuite.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCreditCardPaymentPaysStatement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PaysStatementId",
                table: "CreditCardPayments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CreditCardPayments_PaysStatementId",
                table: "CreditCardPayments",
                column: "PaysStatementId");

            migrationBuilder.AddForeignKey(
                name: "FK_CreditCardPayments_CreditCardStatements_PaysStatementId",
                table: "CreditCardPayments",
                column: "PaysStatementId",
                principalTable: "CreditCardStatements",
                principalColumn: "CreditCardStatementId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CreditCardPayments_CreditCardStatements_PaysStatementId",
                table: "CreditCardPayments");

            migrationBuilder.DropIndex(
                name: "IX_CreditCardPayments_PaysStatementId",
                table: "CreditCardPayments");

            migrationBuilder.DropColumn(
                name: "PaysStatementId",
                table: "CreditCardPayments");
        }
    }
}
