using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinancialSuite.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPersonalLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ScheduledPayments",
                columns: table => new
                {
                    ScheduledPaymentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ScheduleType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CategoryDetailId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PaymentMethodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FrequencyUnit = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    FrequencyInterval = table.Column<int>(type: "int", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    NextGenerationDate = table.Column<DateOnly>(type: "date", nullable: true),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    TermMonths = table.Column<int>(type: "int", nullable: true),
                    TermUnit = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Remarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DateCreated = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DateUpdated = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScheduledPayments", x => x.ScheduledPaymentId);
                    table.ForeignKey(
                        name: "FK_ScheduledPayments_DropDownDetails_CategoryDetailId",
                        column: x => x.CategoryDetailId,
                        principalTable: "DropDownDetails",
                        principalColumn: "DropDownDetailId");
                    table.ForeignKey(
                        name: "FK_ScheduledPayments_DropDownDetails_PaymentMethodId",
                        column: x => x.PaymentMethodId,
                        principalTable: "DropDownDetails",
                        principalColumn: "DropDownDetailId");
                });

            migrationBuilder.CreateTable(
                name: "LedgerTransactions",
                columns: table => new
                {
                    LedgerTransactionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TransactionType = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TransactionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CategoryDetailId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PaymentMethodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ScheduledPaymentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ScheduledPeriodDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ExternalReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Remarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DateCreated = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DateUpdated = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LedgerTransactions", x => x.LedgerTransactionId);
                    table.ForeignKey(
                        name: "FK_LedgerTransactions_DropDownDetails_CategoryDetailId",
                        column: x => x.CategoryDetailId,
                        principalTable: "DropDownDetails",
                        principalColumn: "DropDownDetailId");
                    table.ForeignKey(
                        name: "FK_LedgerTransactions_DropDownDetails_PaymentMethodId",
                        column: x => x.PaymentMethodId,
                        principalTable: "DropDownDetails",
                        principalColumn: "DropDownDetailId");
                    table.ForeignKey(
                        name: "FK_LedgerTransactions_ScheduledPayments_ScheduledPaymentId",
                        column: x => x.ScheduledPaymentId,
                        principalTable: "ScheduledPayments",
                        principalColumn: "ScheduledPaymentId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_LedgerTransactions_CategoryDetailId",
                table: "LedgerTransactions",
                column: "CategoryDetailId");

            migrationBuilder.CreateIndex(
                name: "IX_LedgerTransactions_CreatedBy_ExternalReference",
                table: "LedgerTransactions",
                columns: new[] { "CreatedBy", "ExternalReference" },
                unique: true,
                filter: "[ExternalReference] <> ''");

            migrationBuilder.CreateIndex(
                name: "IX_LedgerTransactions_CreatedBy_TransactionDate",
                table: "LedgerTransactions",
                columns: new[] { "CreatedBy", "TransactionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_LedgerTransactions_PaymentMethodId",
                table: "LedgerTransactions",
                column: "PaymentMethodId");

            migrationBuilder.CreateIndex(
                name: "IX_LedgerTransactions_ScheduledPaymentId_ScheduledPeriodDate",
                table: "LedgerTransactions",
                columns: new[] { "ScheduledPaymentId", "ScheduledPeriodDate" },
                unique: true,
                filter: "[ScheduledPaymentId] IS NOT NULL AND [ScheduledPeriodDate] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduledPayments_CategoryDetailId",
                table: "ScheduledPayments",
                column: "CategoryDetailId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduledPayments_PaymentMethodId",
                table: "ScheduledPayments",
                column: "PaymentMethodId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LedgerTransactions");

            migrationBuilder.DropTable(
                name: "ScheduledPayments");
        }
    }
}
