using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ESoft.Promotions.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPromotionEligibilityScopes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CategoriesJson",
                table: "Promotions",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CustomerIdsJson",
                table: "Promotions",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ProductIdsJson",
                table: "Promotions",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CategoriesJson",
                table: "Promotions");

            migrationBuilder.DropColumn(
                name: "CustomerIdsJson",
                table: "Promotions");

            migrationBuilder.DropColumn(
                name: "ProductIdsJson",
                table: "Promotions");
        }
    }
}
