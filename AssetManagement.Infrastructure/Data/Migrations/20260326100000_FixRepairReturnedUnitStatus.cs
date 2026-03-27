using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManagement.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class FixRepairReturnedUnitStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Fix existing AssetUnit records that were returned from repair to a sub-branch
            // but still have 'Available' status. These should be 'Transferred'.
            migrationBuilder.Sql(@"
                UPDATE AssetUnits
                SET Status = 'Transferred'
                WHERE Status = 'Available'
                AND Id IN (
                    SELECT DISTINCT AssetUnitId
                    FROM AssetLifecycleEvents
                    WHERE EventType = 'RepairReturned'
                )
                AND BranchId IS NOT NULL
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                UPDATE AssetUnits
                SET Status = 'Available'
                WHERE Status = 'Transferred'
                AND Id IN (
                    SELECT DISTINCT AssetUnitId
                    FROM AssetLifecycleEvents
                    WHERE EventType = 'RepairReturned'
                )
            ");
        }
    }
}
