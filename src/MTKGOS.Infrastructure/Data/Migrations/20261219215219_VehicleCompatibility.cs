using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MTKGOS.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class VehicleCompatibility : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "VehicleModels",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Brand = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    Model = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    BrandKey = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    ModelKey = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    Version = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehicleModels", x => x.Id);
                    table.CheckConstraint("CK_Vehicles_Brand", "length(trim(Brand)) BETWEEN 1 AND 60");
                    table.CheckConstraint("CK_Vehicles_Model", "length(trim(Model)) BETWEEN 1 AND 80");
                });

            migrationBuilder.CreateTable(
                name: "PartVehicleCompatibilities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    PartId = table.Column<Guid>(type: "TEXT", nullable: false),
                    VehicleModelId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Engine = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    EngineKey = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    YearFrom = table.Column<int>(type: "INTEGER", nullable: false),
                    YearTo = table.Column<int>(type: "INTEGER", nullable: false),
                    Version = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PartVehicleCompatibilities", x => x.Id);
                    table.CheckConstraint("CK_Compatibility_Engine", "length(trim(Engine)) BETWEEN 1 AND 100");
                    table.CheckConstraint("CK_Compatibility_Years", "YearFrom >= 1900 AND YearTo <= 2100 AND YearFrom <= YearTo");
                    table.ForeignKey(
                        name: "FK_PartVehicleCompatibilities_Parts_PartId",
                        column: x => x.PartId,
                        principalTable: "Parts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PartVehicleCompatibilities_VehicleModels_VehicleModelId",
                        column: x => x.VehicleModelId,
                        principalTable: "VehicleModels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PartVehicleCompatibilities_PartId_VehicleModelId_EngineKey_YearFrom_YearTo",
                table: "PartVehicleCompatibilities",
                columns: new[] { "PartId", "VehicleModelId", "EngineKey", "YearFrom", "YearTo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PartVehicleCompatibilities_VehicleModelId",
                table: "PartVehicleCompatibilities",
                column: "VehicleModelId");

            migrationBuilder.CreateIndex(
                name: "IX_VehicleModels_BrandKey_ModelKey",
                table: "VehicleModels",
                columns: new[] { "BrandKey", "ModelKey" },
                unique: true);

            // Ön kontrol kullanıcıya anlaşılır hata verir; trigger, eşzamanlı iki kayıt
            // aynı kontrolü geçmiş olsa bile çakışan aralıkların yazılmasını engeller.
            migrationBuilder.Sql("""
                CREATE TRIGGER TR_Compatibility_NoOverlap_Insert
                BEFORE INSERT ON PartVehicleCompatibilities
                WHEN EXISTS (
                    SELECT 1 FROM PartVehicleCompatibilities AS existing
                    WHERE existing.PartId = NEW.PartId
                      AND existing.VehicleModelId = NEW.VehicleModelId
                      AND existing.EngineKey = NEW.EngineKey
                      AND existing.YearFrom <= NEW.YearTo
                      AND existing.YearTo >= NEW.YearFrom)
                BEGIN
                    SELECT RAISE(ABORT, 'CompatibilityYearOverlap');
                END;
                """);
            migrationBuilder.Sql("""
                CREATE TRIGGER TR_Compatibility_NoOverlap_Update
                BEFORE UPDATE ON PartVehicleCompatibilities
                WHEN EXISTS (
                    SELECT 1 FROM PartVehicleCompatibilities AS existing
                    WHERE existing.Id <> NEW.Id
                      AND existing.PartId = NEW.PartId
                      AND existing.VehicleModelId = NEW.VehicleModelId
                      AND existing.EngineKey = NEW.EngineKey
                      AND existing.YearFrom <= NEW.YearTo
                      AND existing.YearTo >= NEW.YearFrom)
                BEGIN
                    SELECT RAISE(ABORT, 'CompatibilityYearOverlap');
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS TR_Compatibility_NoOverlap_Update;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS TR_Compatibility_NoOverlap_Insert;");
            migrationBuilder.DropTable(
                name: "PartVehicleCompatibilities");

            migrationBuilder.DropTable(
                name: "VehicleModels");
        }
    }
}
