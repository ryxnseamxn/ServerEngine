using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace provisionerCore.Migrations
{
    /// <inheritdoc />
    public partial class RestrictCatalogDeletes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Rentals_Nodes_NodeId",
                table: "Rentals");

            migrationBuilder.DropForeignKey(
                name: "FK_Rentals_Templates_TemplateId",
                table: "Rentals");

            migrationBuilder.AddForeignKey(
                name: "FK_Rentals_Nodes_NodeId",
                table: "Rentals",
                column: "NodeId",
                principalTable: "Nodes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Rentals_Templates_TemplateId",
                table: "Rentals",
                column: "TemplateId",
                principalTable: "Templates",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Rentals_Nodes_NodeId",
                table: "Rentals");

            migrationBuilder.DropForeignKey(
                name: "FK_Rentals_Templates_TemplateId",
                table: "Rentals");

            migrationBuilder.AddForeignKey(
                name: "FK_Rentals_Nodes_NodeId",
                table: "Rentals",
                column: "NodeId",
                principalTable: "Nodes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Rentals_Templates_TemplateId",
                table: "Rentals",
                column: "TemplateId",
                principalTable: "Templates",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
