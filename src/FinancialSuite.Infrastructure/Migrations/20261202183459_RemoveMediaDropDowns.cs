using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinancialSuite.Infrastructure.Migrations
{
    // Removes the MediaType / MediaStatus dropdown lists left over from the template (MediaLibrary and Projects were
    // dropped by RemoveProjectsAndMediaLibrary, which must run first). Nothing else uses them; the migration stops if
    // anything still does. Down puts the 2 lists and 9 values back with their original ids.
    public partial class RemoveMediaDropDowns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF OBJECT_ID(N'dbo.MediaLibrary', N'U') IS NOT NULL
    THROW 50021, 'RemoveMediaDropDowns: apply RemoveProjectsAndMediaLibrary first (the MediaLibrary table still exists).', 1;

DECLARE @media TABLE (Id uniqueidentifier PRIMARY KEY);
INSERT INTO @media (Id)
SELECT d.DropDownDetailId FROM DropDownDetails d JOIN DropDownCategories c ON c.DropDownCategoryId = d.DropDownCategoryId
WHERE c.Value IN ('MediaType', 'MediaStatus');

IF EXISTS (SELECT 1 FROM Loans WHERE LoanTypeId IN (SELECT Id FROM @media))
   OR EXISTS (SELECT 1 FROM LedgerTransactions WHERE PaymentMethodId IN (SELECT Id FROM @media) OR TransactionCategoryId IN (SELECT Id FROM @media) OR CategoryDetailId IN (SELECT Id FROM @media))
   OR EXISTS (SELECT 1 FROM ScheduledPayments WHERE PaymentMethodId IN (SELECT Id FROM @media) OR TransactionCategoryId IN (SELECT Id FROM @media) OR CategoryDetailId IN (SELECT Id FROM @media))
   OR EXISTS (SELECT 1 FROM SavedTransactions WHERE PaymentMethodId IN (SELECT Id FROM @media) OR TransactionCategoryId IN (SELECT Id FROM @media))
    THROW 50022, 'RemoveMediaDropDowns: a MediaType / MediaStatus value is still in use; nothing was removed.', 1;

DELETE FROM DropDownDetails WHERE DropDownDetailId IN (SELECT Id FROM @media);
DELETE FROM DropDownCategories WHERE Value IN ('MediaType', 'MediaStatus');
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DECLARE @typeDate datetime2 = '2026-11-24T09:50:17.4110334';
DECLARE @statusDate datetime2 = '2026-11-24T09:50:17.4114026';
DECLARE @mediaType uniqueidentifier = '0D0835EE-1372-410F-D5C9-08DF49CD4A56';
DECLARE @mediaStatus uniqueidentifier = '3BD5B420-B294-4687-D5CA-08DF49CD4A56';

IF NOT EXISTS (SELECT 1 FROM DropDownCategories WHERE Value = 'MediaType')
    INSERT INTO DropDownCategories (DropDownCategoryId, Value, CreatedBy, DateCreated, UpdatedBy, DateUpdated, IsActive)
    VALUES (@mediaType, 'MediaType', 'Seeder', @typeDate, '', @typeDate, 1);
IF NOT EXISTS (SELECT 1 FROM DropDownCategories WHERE Value = 'MediaStatus')
    INSERT INTO DropDownCategories (DropDownCategoryId, Value, CreatedBy, DateCreated, UpdatedBy, DateUpdated, IsActive)
    VALUES (@mediaStatus, 'MediaStatus', 'Seeder', @statusDate, '', @statusDate, 1);

SET @mediaType = (SELECT TOP 1 DropDownCategoryId FROM DropDownCategories WHERE Value = 'MediaType');
SET @mediaStatus = (SELECT TOP 1 DropDownCategoryId FROM DropDownCategories WHERE Value = 'MediaStatus');

INSERT INTO DropDownDetails (DropDownDetailId, DropDownCategoryId, Code, DisplayValue, CreatedBy, DateCreated, UpdatedBy, DateUpdated, IsActive, SupportsAutoDeduction, ForMoneyIn, ForMoneyOut)
SELECT v.Id, v.ListId, v.Code, v.DisplayValue, 'Seeder', v.Created, '', v.Created, 1, 0, 1, 1
FROM (VALUES
    ('B6DAF371-62A8-4DE6-3179-08DF49CD4A5C', @mediaType, 'ANIME_SERIES', 'Anime Series', @typeDate),
    ('330FEA70-4658-44AF-317A-08DF49CD4A5C', @mediaType, 'ANIME_MOVIE', 'Anime Movie', @typeDate),
    ('2FCD0465-05FB-43FE-317B-08DF49CD4A5C', @mediaType, 'MOVIE', 'Movie', @typeDate),
    ('E2BEF1EA-3023-4CCF-317C-08DF49CD4A5C', @mediaType, 'SERIES', 'Series', @typeDate),
    ('53850014-E3DC-4DD5-317D-08DF49CD4A5C', @mediaType, 'KDRAMA', 'Kdrama', @typeDate),
    ('A5B171D3-95B9-453F-317E-08DF49CD4A5C', @mediaStatus, 'DONE', 'Done', @statusDate),
    ('B37C81FB-04D6-4745-317F-08DF49CD4A5C', @mediaStatus, 'PENDING', 'Pending', @statusDate),
    ('CB8D6ADC-D2A8-45F8-3180-08DF49CD4A5C', @mediaStatus, 'WAITING', 'Waiting for next season.', @statusDate),
    ('842F6412-8F96-49BB-3181-08DF49CD4A5C', @mediaStatus, 'ONGOING', 'On-going', @statusDate)
) AS v (Id, ListId, Code, DisplayValue, Created)
WHERE NOT EXISTS (SELECT 1 FROM DropDownDetails d WHERE d.DropDownCategoryId = v.ListId AND d.Code = v.Code);
");
        }
    }
}
