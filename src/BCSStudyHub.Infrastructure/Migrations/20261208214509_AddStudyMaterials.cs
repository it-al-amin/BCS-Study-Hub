using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BCSStudyHub.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddStudyMaterials : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StudyMaterials",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    SyllabusItemId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Title = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    Body = table.Column<string>(type: "longtext", maxLength: 20000, nullable: false),
                    Origin = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    Provider = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: true),
                    Model = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: true),
                    UsageId = table.Column<Guid>(type: "char(36)", nullable: true),
                    Status = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    CreatedById = table.Column<Guid>(type: "char(36)", nullable: false),
                    LastEditedById = table.Column<Guid>(type: "char(36)", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: true),
                    ReviewedById = table.Column<Guid>(type: "char(36)", nullable: true),
                    ReviewedAt = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: true),
                    ReviewNote = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    PublishedAt = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyMaterials", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudyMaterials_SyllabusItems_SyllabusItemId",
                        column: x => x.SyllabusItemId,
                        principalTable: "SyllabusItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "StudyMaterialSources",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    MaterialId = table.Column<Guid>(type: "char(36)", nullable: false),
                    DiscoveredContentId = table.Column<Guid>(type: "char(36)", nullable: true),
                    Citation = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyMaterialSources", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudyMaterialSources_DiscoveredContents_DiscoveredContentId",
                        column: x => x.DiscoveredContentId,
                        principalTable: "DiscoveredContents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudyMaterialSources_StudyMaterials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "StudyMaterials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_StudyMaterials_SyllabusItemId_Status",
                table: "StudyMaterials",
                columns: new[] { "SyllabusItemId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_StudyMaterialSources_DiscoveredContentId",
                table: "StudyMaterialSources",
                column: "DiscoveredContentId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyMaterialSources_MaterialId",
                table: "StudyMaterialSources",
                column: "MaterialId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudyMaterialSources");

            migrationBuilder.DropTable(
                name: "StudyMaterials");
        }
    }
}
