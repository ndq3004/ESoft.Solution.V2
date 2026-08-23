using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ESoft.CRM.Infrastructure.Migrations;

public partial class Feature5PreferencesAndAddressConcurrency : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "Locale", table: "Customers", type: "nvarchar(16)", maxLength: 16, nullable: false, defaultValue: "en");
        migrationBuilder.AddColumn<bool>(name: "MarketingEmailsEnabled", table: "Customers", type: "bit", nullable: false, defaultValue: false);
        migrationBuilder.AddColumn<long>(name: "Version", table: "CustomerAddresses", type: "bigint", nullable: false, defaultValue: 1L);
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "Locale", table: "Customers");
        migrationBuilder.DropColumn(name: "MarketingEmailsEnabled", table: "Customers");
        migrationBuilder.DropColumn(name: "Version", table: "CustomerAddresses");
    }
}
