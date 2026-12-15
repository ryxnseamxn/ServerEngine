using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace provisionerCore.Migrations
{
    /// <inheritdoc />
    public partial class RentalTenantEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TenantEmail",
                table: "Rentals",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TenantEmail",
                table: "Rentals");
        }
    }
}
