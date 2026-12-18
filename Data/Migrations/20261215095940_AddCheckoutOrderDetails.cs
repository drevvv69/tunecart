using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TuneCartASP.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCheckoutOrderDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Address",
                table: "SalesTransactions",
                type: "varchar(512)",
                maxLength: 512,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "FulfillmentMethod",
                table: "SalesTransactions",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Store Pickup")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "MobileNumber",
                table: "SalesTransactions",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "PaymentMethod",
                table: "SalesTransactions",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Cash on Delivery / Store Pickup")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<decimal>(
                name: "ProtectionAmount",
                table: "SalesTransactions",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "RecipientName",
                table: "SalesTransactions",
                type: "varchar(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "RegisteredName",
                table: "SalesTransactions",
                type: "varchar(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<bool>(
                name: "RequestBirInvoice",
                table: "SalesTransactions",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "ShippingAmount",
                table: "SalesTransactions",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "SalesTransactions",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Completed")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "StoreMessage",
                table: "SalesTransactions",
                type: "varchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "Tin",
                table: "SalesTransactions",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Address",
                table: "SalesTransactions");

            migrationBuilder.DropColumn(
                name: "FulfillmentMethod",
                table: "SalesTransactions");

            migrationBuilder.DropColumn(
                name: "MobileNumber",
                table: "SalesTransactions");

            migrationBuilder.DropColumn(
                name: "PaymentMethod",
                table: "SalesTransactions");

            migrationBuilder.DropColumn(
                name: "ProtectionAmount",
                table: "SalesTransactions");

            migrationBuilder.DropColumn(
                name: "RecipientName",
                table: "SalesTransactions");

            migrationBuilder.DropColumn(
                name: "RegisteredName",
                table: "SalesTransactions");

            migrationBuilder.DropColumn(
                name: "RequestBirInvoice",
                table: "SalesTransactions");

            migrationBuilder.DropColumn(
                name: "ShippingAmount",
                table: "SalesTransactions");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "SalesTransactions");

            migrationBuilder.DropColumn(
                name: "StoreMessage",
                table: "SalesTransactions");

            migrationBuilder.DropColumn(
                name: "Tin",
                table: "SalesTransactions");
        }
    }
}
