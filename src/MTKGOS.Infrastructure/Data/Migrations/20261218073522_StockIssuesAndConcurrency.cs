using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MTKGOS.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class StockIssuesAndConcurrency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Movements_Type",
                table: "StockMovements");

            migrationBuilder.AddColumn<Guid>(
                name: "Version",
                table: "Parts",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddCheckConstraint(
                name: "CK_Movements_Type",
                table: "StockMovements",
                sql: "Type IN (1, 2, 3)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Movements_Type",
                table: "StockMovements");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "Parts");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Movements_Type",
                table: "StockMovements",
                sql: "Type IN (1, 2)");
        }
    }
}
