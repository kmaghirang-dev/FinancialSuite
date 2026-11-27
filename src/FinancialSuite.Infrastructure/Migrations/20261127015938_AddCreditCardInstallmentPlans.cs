using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinancialSuite.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCreditCardInstallmentPlans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Fees",
                table: "CreditCardStatements",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "InterestCharges",
                table: "CreditCardStatements",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "OtherAdjustments",
                table: "CreditCardStatements",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Purchases",
                table: "CreditCardStatements",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RefundsAndCredits",
                table: "CreditCardStatements",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CreditCardInstallmentPlans",
                columns: table => new
                {
                    CreditCardInstallmentPlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreditCardId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConversionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ConvertedAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TermMonths = table.Column<int>(type: "int", nullable: false),
                    MonthlyAmortization = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ProcessingFee = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FirstBillingDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PreTerminationDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Reference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DateCreated = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DateUpdated = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CreditCardInstallmentPlans", x => x.CreditCardInstallmentPlanId);
                    table.ForeignKey(
                        name: "FK_CreditCardInstallmentPlans_CreditCards_CreditCardId",
                        column: x => x.CreditCardId,
                        principalTable: "CreditCards",
                        principalColumn: "CreditCardId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_CreditCardInstallmentPlans_CreditCardId_ConversionDate",
                table: "CreditCardInstallmentPlans",
                columns: new[] { "CreditCardId", "ConversionDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CreditCardInstallmentPlans");

            migrationBuilder.DropColumn(
                name: "Fees",
                table: "CreditCardStatements");

            migrationBuilder.DropColumn(
                name: "InterestCharges",
                table: "CreditCardStatements");

            migrationBuilder.DropColumn(
                name: "OtherAdjustments",
                table: "CreditCardStatements");

            migrationBuilder.DropColumn(
                name: "Purchases",
                table: "CreditCardStatements");

            migrationBuilder.DropColumn(
                name: "RefundsAndCredits",
                table: "CreditCardStatements");
        }
    }
}
