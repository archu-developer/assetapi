using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManagement.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddServiceWorkflowsAndTechnician : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Columns and table already exist in DB from runtime migration.
            // This migration is a no-op to sync migration history.

            // Ensure Technicians table exists
            migrationBuilder.Sql(@"
                CREATE TABLE IF NOT EXISTS ""Technicians"" (
                    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_Technicians"" PRIMARY KEY AUTOINCREMENT,
                    ""CompanyId"" INTEGER NOT NULL,
                    ""Name"" TEXT NOT NULL,
                    ""Phone"" TEXT NULL,
                    ""Email"" TEXT NULL,
                    ""Specialization"" TEXT NULL,
                    ""IsActive"" INTEGER NOT NULL DEFAULT 1,
                    ""CreatedAt"" TEXT NOT NULL,
                    ""CreatedBy"" TEXT NULL,
                    ""LastModifiedAt"" TEXT NULL,
                    ""LastModifiedBy"" TEXT NULL,
                    ""IsDeleted"" INTEGER NOT NULL DEFAULT 0
                );
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "Technicians");
        }
    }
}
