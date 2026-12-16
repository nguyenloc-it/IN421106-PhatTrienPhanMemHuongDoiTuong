using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FreshFruitMS.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Stage4StockAdjustments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "products",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<decimal>(
                name: "stock_delta",
                table: "inventory_voucher_items",
                type: "numeric(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_inventory_voucher_items_stock_delta_non_zero",
                table: "inventory_voucher_items",
                sql: "\"stock_delta\" IS NULL OR \"stock_delta\" <> 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_inventory_voucher_items_stock_delta_non_zero",
                table: "inventory_voucher_items");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "products");

            migrationBuilder.DropColumn(
                name: "stock_delta",
                table: "inventory_voucher_items");
        }
    }
}
