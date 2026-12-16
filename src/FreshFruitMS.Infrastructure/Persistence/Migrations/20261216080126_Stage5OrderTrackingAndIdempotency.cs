using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FreshFruitMS.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Stage5OrderTrackingAndIdempotency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "idempotency_key",
                table: "orders",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "request_fingerprint",
                table: "orders",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "order_id",
                table: "inventory_vouchers",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_orders_idempotency_key",
                table: "orders",
                column: "idempotency_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_inventory_vouchers_order_id",
                table: "inventory_vouchers",
                column: "order_id");

            migrationBuilder.AddForeignKey(
                name: "FK_inventory_vouchers_orders_order_id",
                table: "inventory_vouchers",
                column: "order_id",
                principalTable: "orders",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_inventory_vouchers_orders_order_id",
                table: "inventory_vouchers");

            migrationBuilder.DropIndex(
                name: "IX_orders_idempotency_key",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "IX_inventory_vouchers_order_id",
                table: "inventory_vouchers");

            migrationBuilder.DropColumn(
                name: "idempotency_key",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "request_fingerprint",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "order_id",
                table: "inventory_vouchers");
        }
    }
}
