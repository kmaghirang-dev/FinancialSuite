using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinancialSuite.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddLoanAdvanceAdjustments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LoanAdvanceDeductions_LoanPayments_SourcePaymentId",
                table: "LoanAdvanceDeductions");

            migrationBuilder.DropIndex(
                name: "IX_LoanAdvanceDeductions_SourcePaymentId",
                table: "LoanAdvanceDeductions");

            migrationBuilder.DropColumn(
                name: "SourcePaymentId",
                table: "LoanAdvanceDeductions");

            migrationBuilder.CreateTable(
                name: "LoanAdvanceAdjustments",
                columns: table => new
                {
                    LoanAdvanceAdjustmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AdjustmentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DateCreated = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DateUpdated = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoanAdvanceAdjustments", x => x.LoanAdvanceAdjustmentId);
                    table.ForeignKey(
                        name: "FK_LoanAdvanceAdjustments_Loans_LoanId",
                        column: x => x.LoanId,
                        principalTable: "Loans",
                        principalColumn: "LoanId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_LoanAdvanceAdjustments_LoanId_AdjustmentDate",
                table: "LoanAdvanceAdjustments",
                columns: new[] { "LoanId", "AdjustmentDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LoanAdvanceAdjustments");

            migrationBuilder.AddColumn<Guid>(
                name: "SourcePaymentId",
                table: "LoanAdvanceDeductions",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_LoanAdvanceDeductions_SourcePaymentId",
                table: "LoanAdvanceDeductions",
                column: "SourcePaymentId");

            migrationBuilder.AddForeignKey(
                name: "FK_LoanAdvanceDeductions_LoanPayments_SourcePaymentId",
                table: "LoanAdvanceDeductions",
                column: "SourcePaymentId",
                principalTable: "LoanPayments",
                principalColumn: "LoanPaymentId");
        }
    }
}
