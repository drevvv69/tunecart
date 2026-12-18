using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TuneCartASP.Data.Migrations;

public partial class AddInstrumentImagePaths : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            "UPDATE `Instruments` SET `ImageUrl` = '/images/placeholder-instrument.svg' WHERE `ImageUrl` IS NULL;");

        migrationBuilder.AlterColumn<string>(
            name: "ImageUrl",
            table: "Instruments",
            type: "longtext",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "longtext",
            oldNullable: true);

        migrationBuilder.AddColumn<string>(
            name: "SecondaryImagesJson",
            table: "Instruments",
            type: "longtext",
            nullable: true);

        migrationBuilder.Sql(
            "UPDATE `Instruments` SET `SecondaryImagesJson` = '[]' WHERE `SecondaryImagesJson` IS NULL;");

        migrationBuilder.AlterColumn<string>(
            name: "SecondaryImagesJson",
            table: "Instruments",
            type: "longtext",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "longtext",
            oldNullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "SecondaryImagesJson",
            table: "Instruments");

        migrationBuilder.AlterColumn<string>(
            name: "ImageUrl",
            table: "Instruments",
            type: "longtext",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "longtext");
    }
}
