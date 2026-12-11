using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace provisionerCore.Migrations
{
    /// <inheritdoc />
    public partial class TemplateRequiresEula : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "RequiresEula",
                table: "Templates",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RequiresEula",
                table: "Templates");
        }
    }
}
