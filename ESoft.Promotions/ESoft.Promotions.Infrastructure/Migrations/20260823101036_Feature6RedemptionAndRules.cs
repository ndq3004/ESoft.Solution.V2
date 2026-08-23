using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ESoft.Promotions.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Feature6RedemptionAndRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Priority",
                table: "Promotions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "Stackable",
                table: "Promotions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "PromotionRedemptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PromotionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PromotionRedemptions", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PromotionRedemptions_PromotionId_CustomerId_OrderId",
                table: "PromotionRedemptions",
                columns: new[] { "PromotionId", "CustomerId", "OrderId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PromotionRedemptions_PromotionId_Status",
                table: "PromotionRedemptions",
                columns: new[] { "PromotionId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PromotionRedemptions");

            migrationBuilder.DropColumn(
                name: "Priority",
                table: "Promotions");

            migrationBuilder.DropColumn(
                name: "Stackable",
                table: "Promotions");
        }
    }
}
