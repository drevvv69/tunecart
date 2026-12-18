using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TuneCartASP.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSavedStudios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SavedStudios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    CustomerId = table.Column<string>(type: "varchar(255)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    StudioRoomId = table.Column<int>(type: "int", nullable: false),
                    SavedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SavedStudios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SavedStudios_StudioRooms_StudioRoomId",
                        column: x => x.StudioRoomId,
                        principalTable: "StudioRooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_SavedStudios_CustomerId_StudioRoomId",
                table: "SavedStudios",
                columns: new[] { "CustomerId", "StudioRoomId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SavedStudios_StudioRoomId",
                table: "SavedStudios",
                column: "StudioRoomId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SavedStudios");
        }
    }
}
