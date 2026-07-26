using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ESoft.Orders.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class P5AuthoritativePriceSnapshot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PriceCalculatedAtUtc",
                table: "OrderLines",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<Guid>(
                name: "PriceVersion",
                table: "OrderLines",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrderLines_PriceVersion",
                table: "OrderLines",
                column: "PriceVersion");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_OrderLines_PriceVersion",
                table: "OrderLines");

            migrationBuilder.DropColumn(
                name: "PriceCalculatedAtUtc",
                table: "OrderLines");

            migrationBuilder.DropColumn(
                name: "PriceVersion",
                table: "OrderLines");
        }
    }
}
