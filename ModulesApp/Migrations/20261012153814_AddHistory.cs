using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ModulesApp.Migrations
{
    /// <inheritdoc />
    public partial class AddHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HistorySettings",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ModuleId = table.Column<long>(type: "bigint", nullable: true),
                    BackgroundServiceId = table.Column<long>(type: "bigint", nullable: true),
                    Interval = table.Column<int>(type: "integer", nullable: false),
                    RetentionDays = table.Column<int>(type: "integer", nullable: true),
                    Enabled = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistorySettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HistorySettings_BackgroundService_BackgroundServiceId",
                        column: x => x.BackgroundServiceId,
                        principalTable: "BackgroundService",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HistorySettings_Module_ModuleId",
                        column: x => x.ModuleId,
                        principalTable: "Module",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HistoryKey",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    HistorySettingsId = table.Column<long>(type: "bigint", nullable: false),
                    Key = table.Column<string>(type: "text", nullable: false),
                    Enabled = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistoryKey", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HistoryKey_HistorySettings_HistorySettingsId",
                        column: x => x.HistorySettingsId,
                        principalTable: "HistorySettings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HistoryRecord",
                columns: table => new
                {
                    HistoryKeyId = table.Column<long>(type: "bigint", nullable: false),
                    BucketStart = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Sum = table.Column<double>(type: "double precision", nullable: false),
                    Count = table.Column<int>(type: "integer", nullable: false),
                    Min = table.Column<double>(type: "double precision", nullable: false),
                    Max = table.Column<double>(type: "double precision", nullable: false),
                    Last = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistoryRecord", x => new { x.HistoryKeyId, x.BucketStart });
                    table.ForeignKey(
                        name: "FK_HistoryRecord_HistoryKey_HistoryKeyId",
                        column: x => x.HistoryKeyId,
                        principalTable: "HistoryKey",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("Npgsql:StorageParameter:fillfactor", 90);

            migrationBuilder.CreateIndex(
                name: "IX_HistoryKey_HistorySettingsId_Key",
                table: "HistoryKey",
                columns: new[] { "HistorySettingsId", "Key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HistorySettings_BackgroundServiceId",
                table: "HistorySettings",
                column: "BackgroundServiceId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HistorySettings_ModuleId",
                table: "HistorySettings",
                column: "ModuleId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HistoryRecord");

            migrationBuilder.DropTable(
                name: "HistoryKey");

            migrationBuilder.DropTable(
                name: "HistorySettings");
        }
    }
}
